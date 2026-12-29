-- One-time manual migration: run by hand against TEST, then PROD, as the report schema has no
-- in-repo migration tooling (its tables were set up directly, outside source control, when the
-- Report Builder schema was created).
--
-- VPR-104 added a dedicated 'Integer' column format so whole numbers (e.g. Award Year) display
-- without ReportCellFormatter's thousands separator and decimals, but only new columns default to
-- it (report-admin-form.ts's FORMATS_BY_KIND). Existing report_column rows saved as 'Number' when
-- the only format was 'Number' still show "2,025": re-saving the report alone won't fix one, since
-- the editor loads each column's stored format as-is rather than recomputing it from its source
-- column's kind - an admin has to pick "Whole number" for it there themselves. This script handles
-- the columns it can confidently match by name; for any other 'Number' column that should really be
-- a whole number, an admin still needs to switch it in the editor.
--
-- A whole-number SQL type alone doesn't single out a year column - it also matches a count like
-- Scholarship Year Summary's Total Applicants/Total Awards, which should keep its thousands
-- separator. So this only touches columns whose name itself looks like a year (ends in "Year",
-- e.g. AwardYear), not every int/bigint/etc. column, for both view-backed and procedure-backed
-- reports.
BEGIN TRANSACTION;

-- No PRIMARY KEY: a report with two matching columns (AwardYear and TermYear, say) outputs its
-- id once per row, and the DISTINCT below already collapses that for the concurrency-stamp update.
DECLARE @ChangedReports TABLE (ReportId int);

WITH ViewColumns AS (
    SELECT o.name AS ReportSource, c.name AS ColumnName, TYPE_NAME(c.system_type_id) AS SqlType
    FROM sys.objects o
    JOIN sys.columns c ON c.object_id = o.object_id
    WHERE o.schema_id = SCHEMA_ID('report') AND o.type = 'V'
),
ProcedureColumns AS (
    -- Same sys.dm_exec_describe_first_result_set call ReportSourceMetadataReader.DescribeProcedureResultAsync
    -- makes at runtime: it describes the shape without executing the procedure's body.
    SELECT o.name AS ReportSource, d.name AS ColumnName, d.system_type_name AS SqlType
    FROM sys.objects o
    CROSS APPLY sys.dm_exec_describe_first_result_set(
        N'EXEC [report].[' + REPLACE(o.name, N']', N']]') + N']', NULL, 0) d
    WHERE o.schema_id = SCHEMA_ID('report') AND o.type = 'P' AND d.error_number IS NULL
),
SourceColumns AS (
    SELECT ReportSource, ColumnName, SqlType FROM ViewColumns
    UNION ALL
    SELECT ReportSource, ColumnName, SqlType FROM ProcedureColumns
)
UPDATE rc
SET rc.datatype = 'Integer'
OUTPUT inserted.reportId INTO @ChangedReports(ReportId)
FROM report.report_column rc
JOIN report.report r ON r.id = rc.reportId
JOIN SourceColumns sc ON sc.ReportSource = r.[source] AND sc.ColumnName = rc.[column]
WHERE rc.datatype = 'Number'
  AND sc.SqlType IN ('tinyint', 'smallint', 'int', 'bigint')
  AND sc.ColumnName LIKE '%Year';

-- Bump each changed report's concurrency stamp (ReportAdminService.UpdateAsync compares this
-- against the value the editor loaded, and replaces every report_column row from the form's own
-- data on save): without it, an editor already open on one of these reports before this script ran
-- would hit no conflict and silently revert its column back to 'Number' on its next save.
UPDATE r
SET r.modified = GETDATE(), r.modifiedBy = 'MigrateNumberFormatToInteger.sql'
FROM report.report r
WHERE r.id IN (SELECT DISTINCT ReportId FROM @ChangedReports);

COMMIT TRANSACTION;
