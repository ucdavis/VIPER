-- One-time manual migration: run by hand against TEST, then PROD, as the report schema has no
-- in-repo migration tooling (its tables were set up directly, outside source control, when the
-- Report Builder schema was created).
--
-- The failures page (ReportProblemService.GetFailuresAsync) filters report.report_runLog on
-- "errorMessage is not null and ran >= @since" with no reportId predicate, so the existing
-- IX_report_runLog_reportId_ran (reportId, ran) can't be seeked on that query: reportId is its
-- leading column. This filtered index matches the query directly - it only covers failed runs,
-- which are a small fraction of the table, and lets the failures page seek straight to them in
-- ran order instead of scanning every row.
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = 'IX_report_runLog_ran_errorMessage'
      AND object_id = OBJECT_ID('report.report_runLog')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_report_runLog_ran_errorMessage
        ON report.report_runLog (ran DESC)
        INCLUDE (reportId, errorMessage)
        WHERE errorMessage IS NOT NULL;
END
