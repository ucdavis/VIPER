/*
ServiceRequestDetail, ManualPreScheduleItem and their SNAP_ copies: fill in NULL yes/no flags and
make the columns NOT NULL, with a default of 0.

  - ServiceRequestDetail.tentative and SNAP_ServiceRequestDetail.tentative
  - ManualPreScheduleItem.FromPriorYear and SNAP_ManualPreScheduleItem.FromPriorYear

The fix sets NULL to 0. Run it only after CF's changes are deployed: the request detail insert in
CFC/ServiceRequest.cfc (createServiceRequestDetail) sends 0 when no value is given, and the group
preschedule insert in CFC/PreSchedule.cfc sends 0. Before those changes, both inserts write NULL,
and they would fail once the columns are NOT NULL. CF's request detail update
(updateServiceRequestDetail) also sends 0 when it gets no value, once the same CF changes are
deployed. Its one caller, the student request form, always passes a value.

The fix adds DEFAULT 0 to both tentative columns. Both FromPriorYear columns already have it. The
defaults don't replace the CF changes, since a default applies only when an insert leaves the column
out, and these inserts send NULL.

usp_snapshot_for_brain fills the SNAP_ tables from the main tables, column by column. The Brain
writes SNAP_ManualPreScheduleItem, always with FromPriorYear 1, and doesn't map
SNAP_ServiceRequestDetail.tentative. The Brain reads and writes the SNAP_ tables during a run, so
the fix shouldn't run while the Brain runs.

The External Requests report (reports/inc_externalRequests.cfm) filters "Exclude" tentative
requests with tentative <> 1 in a query of queries. CF keeps NULL rows in that filter, so the
report already treats NULL as 0 and shows the same requests after the fix.

SQL Server doesn't change the nullability of a column that an index uses, and
IX_ServReqDetail_week_ID includes tentative. The fix drops IX_ServReqDetail_week_ID and creates it
again with the same columns and default storage options. The preview shows the index's current
fill factor and compression. If either isn't the default (0 and NONE), change the CREATE INDEX to
match before applying.

The apply output lists every changed row with its old value, for restoring it by hand. The apply's
four row counts and result files are, in order, the updates of ServiceRequestDetail,
SNAP_ServiceRequestDetail, ManualPreScheduleItem and SNAP_ManualPreScheduleItem. A second run
skips any default that already exists, and skips the index rebuild and the NOT NULL changes once
all four flags are NOT NULL. ALTER TABLE reports no row count, so the runner always asks for
confirmation before applying. The dry run locks the four tables
until it rolls back, and CF pages that use them wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 14-tentative-FromPriorYear-not-null [apply]

CF pages to check, after:
  - As a student (Impersonate in the left nav): add a vacation request, then edit an external
    request with Tentative ticked and unticked. All three saves should succeed.
  - Prescheduling: add a group preschedule.
  - Reports > External Requests, with Tentative set to Exclude and to Only Tentative.
*/

-- @safeText: TableName, ColumnName, DefaultName, DefaultDefinition, IndexName, CompressionDesc, StatName

-- @preview
-- NULL rows per flag. The fix sets them all to 0.
SELECT 'ServiceRequestDetail' AS TableName, 'tentative' AS ColumnName, COUNT(*) AS NullRows
FROM ClinicalScheduler.dbo.ServiceRequestDetail AS srd
WHERE srd.tentative IS NULL
UNION ALL
SELECT 'SNAP_ServiceRequestDetail', 'tentative', COUNT(*)
FROM ClinicalScheduler.dbo.SNAP_ServiceRequestDetail AS ssrd
WHERE ssrd.tentative IS NULL
UNION ALL
SELECT 'ManualPreScheduleItem', 'FromPriorYear', COUNT(*)
FROM ClinicalScheduler.dbo.ManualPreScheduleItem AS mpi
WHERE mpi.FromPriorYear IS NULL
UNION ALL
SELECT 'SNAP_ManualPreScheduleItem', 'FromPriorYear', COUNT(*)
FROM ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem AS smpi
WHERE smpi.FromPriorYear IS NULL;

-- ServiceRequestDetail rows with NULL tentative, by the request's grad year.
SELECT
    sr.GradYear,
    COUNT(*) AS NullTentativeRows
FROM ClinicalScheduler.dbo.ServiceRequestDetail AS srd
INNER JOIN ClinicalScheduler.dbo.ServiceRequest AS sr
    ON sr.Request_ID = srd.Request_ID
WHERE srd.tentative IS NULL
GROUP BY sr.GradYear
ORDER BY sr.GradYear DESC;

-- Current nullability and default of each flag.
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    c.is_nullable AS IsNullable,
    dc.name AS DefaultName,
    dc.definition AS DefaultDefinition
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
LEFT JOIN ClinicalScheduler.sys.default_constraints AS dc
    ON dc.parent_object_id = c.object_id
    AND dc.parent_column_id = c.column_id
WHERE (t.name IN ('ServiceRequestDetail', 'SNAP_ServiceRequestDetail') AND c.name = 'tentative')
    OR (t.name IN ('ManualPreScheduleItem', 'SNAP_ManualPreScheduleItem') AND c.name = 'FromPriorYear')
ORDER BY t.name;

-- Storage options of IX_ServReqDetail_week_ID, which the fix drops and creates again.
SELECT
    i.name AS IndexName,
    i.fill_factor AS IndexFillFactor,
    i.is_padded AS IsPadded,
    p.data_compression_desc AS CompressionDesc
FROM ClinicalScheduler.sys.indexes AS i
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = i.object_id
INNER JOIN ClinicalScheduler.sys.partitions AS p
    ON p.object_id = i.object_id
    AND p.index_id = i.index_id
WHERE t.name = 'ServiceRequestDetail'
    AND i.name = 'IX_ServReqDetail_week_ID';

-- Indexes other than IX_ServReqDetail_week_ID that use the flags. Should return no rows, or the
-- apply fails at their ALTER COLUMN.
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    i.name AS IndexName
FROM ClinicalScheduler.sys.index_columns AS ic
INNER JOIN ClinicalScheduler.sys.indexes AS i
    ON i.object_id = ic.object_id
    AND i.index_id = ic.index_id
INNER JOIN ClinicalScheduler.sys.columns AS c
    ON c.object_id = ic.object_id
    AND c.column_id = ic.column_id
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = ic.object_id
WHERE ((t.name IN ('ServiceRequestDetail', 'SNAP_ServiceRequestDetail') AND c.name = 'tentative')
    OR (t.name IN ('ManualPreScheduleItem', 'SNAP_ManualPreScheduleItem') AND c.name = 'FromPriorYear'))
    AND i.name <> 'IX_ServReqDetail_week_ID';

-- Statistics on the flags. One made by CREATE STATISTICS (UserCreated 1) can block ALTER COLUMN.
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    st.name AS StatName,
    st.user_created AS UserCreated
FROM ClinicalScheduler.sys.stats AS st
INNER JOIN ClinicalScheduler.sys.stats_columns AS sc
    ON sc.object_id = st.object_id
    AND sc.stats_id = st.stats_id
INNER JOIN ClinicalScheduler.sys.columns AS c
    ON c.object_id = sc.object_id
    AND c.column_id = sc.column_id
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = st.object_id
WHERE (t.name IN ('ServiceRequestDetail', 'SNAP_ServiceRequestDetail') AND c.name = 'tentative')
    OR (t.name IN ('ManualPreScheduleItem', 'SNAP_ManualPreScheduleItem') AND c.name = 'FromPriorYear')
ORDER BY t.name, st.name;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.DF_ServiceRequestDetail_tentative') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ServiceRequestDetail
        ADD CONSTRAINT DF_ServiceRequestDetail_tentative DEFAULT ((0)) FOR tentative;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_SNAP_ServiceRequestDetail_tentative') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequestDetail
        ADD CONSTRAINT DF_SNAP_ServiceRequestDetail_tentative DEFAULT ((0)) FOR tentative;

UPDATE srd
SET srd.tentative = 0
OUTPUT
    deleted.ServiceRequestDetail_ID,
    deleted.tentative
FROM ClinicalScheduler.dbo.ServiceRequestDetail AS srd
WHERE srd.tentative IS NULL;

UPDATE ssrd
SET ssrd.tentative = 0
OUTPUT
    deleted.ServiceRequestDetail_ID,
    deleted.tentative
FROM ClinicalScheduler.dbo.SNAP_ServiceRequestDetail AS ssrd
WHERE ssrd.tentative IS NULL;

UPDATE mpi
SET mpi.FromPriorYear = 0
OUTPUT
    deleted.Preschedule_ID,
    deleted.FromPriorYear
FROM ClinicalScheduler.dbo.ManualPreScheduleItem AS mpi
WHERE mpi.FromPriorYear IS NULL;

UPDATE smpi
SET smpi.FromPriorYear = 0
OUTPUT
    deleted.Preschedule_ID,
    deleted.FromPriorYear
FROM ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem AS smpi
WHERE smpi.FromPriorYear IS NULL;

-- Skipped once all four flags are NOT NULL.
IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.sys.columns AS c
    INNER JOIN ClinicalScheduler.sys.tables AS t
        ON t.object_id = c.object_id
    WHERE c.is_nullable = 1
        AND ((t.name IN ('ServiceRequestDetail', 'SNAP_ServiceRequestDetail') AND c.name = 'tentative')
            OR (t.name IN ('ManualPreScheduleItem', 'SNAP_ManualPreScheduleItem') AND c.name = 'FromPriorYear'))
)
BEGIN
    DROP INDEX IX_ServReqDetail_week_ID ON ClinicalScheduler.dbo.ServiceRequestDetail;

    ALTER TABLE ClinicalScheduler.dbo.ServiceRequestDetail ALTER COLUMN tentative bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequestDetail ALTER COLUMN tentative bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.ManualPreScheduleItem ALTER COLUMN FromPriorYear bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem ALTER COLUMN FromPriorYear bit NOT NULL;

    CREATE NONCLUSTERED INDEX IX_ServReqDetail_week_ID ON ClinicalScheduler.dbo.ServiceRequestDetail (Week_ID ASC)
        INCLUDE (Detail, DetailWeeks, External_ID, Request_ID, Rot_ID, ServiceRequestDetail_ID, tentative, VacType);
END;

-- @verify
-- Every flag should have IsNullable 0 and DefaultDefinition ((0)).
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    c.is_nullable AS IsNullable,
    dc.name AS DefaultName,
    dc.definition AS DefaultDefinition
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
LEFT JOIN ClinicalScheduler.sys.default_constraints AS dc
    ON dc.parent_object_id = c.object_id
    AND dc.parent_column_id = c.column_id
WHERE (t.name IN ('ServiceRequestDetail', 'SNAP_ServiceRequestDetail') AND c.name = 'tentative')
    OR (t.name IN ('ManualPreScheduleItem', 'SNAP_ManualPreScheduleItem') AND c.name = 'FromPriorYear')
ORDER BY t.name;

-- Columns of IX_ServReqDetail_week_ID: should be 9 (Week_ID and 8 included).
SELECT COUNT(*) AS IxServReqDetailWeekIdColumns
FROM ClinicalScheduler.sys.index_columns AS ic
INNER JOIN ClinicalScheduler.sys.indexes AS i
    ON i.object_id = ic.object_id
    AND i.index_id = ic.index_id
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = i.object_id
WHERE t.name = 'ServiceRequestDetail'
    AND i.name = 'IX_ServReqDetail_week_ID';
