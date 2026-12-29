/*
studentSchedule, Week, Service, Didactic, Status, externalRequest, ClinicalEmphasis: fill in NULL
yes/no flags, make the columns NOT NULL, and give each one a default.

The fix sets NULL to 0, except in Didactic.active, where it sets 1, the value CF writes on every
save. CF writes NULL to these columns only through inserts that leave a column out: the
studentSchedule inserts leave out notEnrolled, which has no default, and createService writes only
Service.Active, leaving out the other ten Service flags. The defaults on notEnrolled and those ten
flags keep the inserts working once the columns are NOT NULL. CF's inserts write a value to the
other flags, apart from ClinicalEmphasis.Active, whose table CF never writes. The Brain reads Week
and Service but doesn't write them.

The default is 1 for Didactic.active and 0 for every other flag. The fix adds the 18 that are
missing. The three studentSchedule flags notGraded, incomplete and makeUp, Status.DefaultGradYear and
ClinicalEmphasis.Active already default to 0.

SQL Server doesn't change the nullability of a column that an index uses. IX_Rot_ID includes the
four studentSchedule flags, and IX_ClinicalEmphasis_Active is on ClinicalEmphasis.Active. The fix
drops both indexes and creates them again with the same columns and default storage options. The
preview shows each index's current fill factor and compression. If either isn't the default (0 and
NONE), change the CREATE INDEX to match before applying.

The apply output lists every changed row with its old values, for restoring them by hand.

A second run skips any default that already exists, and skips the index rebuild and the NOT NULL
changes once all 23 flags are NOT NULL.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying.
The apply's seven row counts and result files are, in order, the updates of studentSchedule, Week,
Service, Status, externalRequest, ClinicalEmphasis and Didactic. The dry run locks the seven tables
until it rolls back, and CF pages that use them wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 11-bit-flags-not-null [apply]

CF pages to check, after:
  - Manage > Services: add a service, then save it with its checkboxes unticked.
  - A student's schedule: add the student to a rotation for a week, and check that the INC, NG and
    MU badges on existing weeks show as before.
  - Manage > Year settings: save a year's settings.
  - External requests, as a student: create a request, then edit it.
*/

-- @safeText: TableName, ColumnName, DefaultName, DefaultDefinition, IndexName, CompressionDesc, StatName

-- @preview
-- NULL rows per flag, and the value the fix sets them to.
SELECT 'studentSchedule' AS TableName, 'notGraded' AS ColumnName, 0 AS BackfillTo, COUNT(*) AS NullRows
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.notGraded IS NULL
UNION ALL
SELECT 'studentSchedule', 'incomplete', 0, COUNT(*)
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.incomplete IS NULL
UNION ALL
SELECT 'studentSchedule', 'makeUp', 0, COUNT(*)
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.makeUp IS NULL
UNION ALL
SELECT 'studentSchedule', 'notEnrolled', 0, COUNT(*)
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.notEnrolled IS NULL
UNION ALL
SELECT 'Week', 'StartWeek', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Week AS w
WHERE w.StartWeek IS NULL
UNION ALL
SELECT 'Service', 'CountsForVMTHWeeks', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.CountsForVMTHWeeks IS NULL
UNION ALL
SELECT 'Service', 'SA_Service', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.SA_Service IS NULL
UNION ALL
SELECT 'Service', 'LA_Service', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.LA_Service IS NULL
UNION ALL
SELECT 'Didactic', 'active', 1, COUNT(*)
FROM ClinicalScheduler.dbo.Didactic AS d
WHERE d.active IS NULL
UNION ALL
SELECT 'Week', 'ForcedVacation', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Week AS w
WHERE w.ForcedVacation IS NULL
UNION ALL
SELECT 'Service', 'Intensive', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.Intensive IS NULL
UNION ALL
SELECT 'Service', 'Approval', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.Approval IS NULL
UNION ALL
SELECT 'Service', 'SummerUnderclass', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.SummerUnderclass IS NULL
UNION ALL
SELECT 'Service', 'SummerVisiting', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.SummerVisiting IS NULL
UNION ALL
SELECT 'Service', 'EligForECWeekend', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.EligForECWeekend IS NULL
UNION ALL
SELECT 'Service', 'Active', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.Active IS NULL
UNION ALL
SELECT 'Service', 'Requestable', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.Requestable IS NULL
UNION ALL
SELECT 'Service', 'RateCrowding', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.RateCrowding IS NULL
UNION ALL
SELECT 'Status', 'PublishSchedule', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Status AS st
WHERE st.PublishSchedule IS NULL
UNION ALL
SELECT 'Status', 'DefaultGradYear', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Status AS st
WHERE st.DefaultGradYear IS NULL
UNION ALL
SELECT 'Status', 'DefaultSelectionYear', 0, COUNT(*)
FROM ClinicalScheduler.dbo.Status AS st
WHERE st.DefaultSelectionYear IS NULL
UNION ALL
SELECT 'externalRequest', 'returning', 0, COUNT(*)
FROM ClinicalScheduler.dbo.externalRequest AS er
WHERE er.returning IS NULL
UNION ALL
SELECT 'ClinicalEmphasis', 'Active', 0, COUNT(*)
FROM ClinicalScheduler.dbo.ClinicalEmphasis AS ce
WHERE ce.Active IS NULL;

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
WHERE (t.name = 'studentSchedule' AND c.name IN ('notGraded', 'incomplete', 'makeUp', 'notEnrolled'))
    OR (t.name = 'Week' AND c.name IN ('StartWeek', 'ForcedVacation'))
    OR (t.name = 'Service' AND c.name IN ('CountsForVMTHWeeks', 'SA_Service', 'LA_Service', 'Intensive',
        'Approval', 'SummerUnderclass', 'SummerVisiting', 'EligForECWeekend', 'Active', 'Requestable',
        'RateCrowding'))
    OR (t.name = 'Didactic' AND c.name = 'active')
    OR (t.name = 'Status' AND c.name IN ('PublishSchedule', 'DefaultGradYear', 'DefaultSelectionYear'))
    OR (t.name = 'externalRequest' AND c.name = 'returning')
    OR (t.name = 'ClinicalEmphasis' AND c.name = 'Active')
ORDER BY t.name, c.column_id;

-- Storage options of IX_Rot_ID and IX_ClinicalEmphasis_Active, which the fix drops and creates again.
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
WHERE (t.name = 'studentSchedule' AND i.name = 'IX_Rot_ID')
    OR (t.name = 'ClinicalEmphasis' AND i.name = 'IX_ClinicalEmphasis_Active');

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
WHERE (t.name = 'studentSchedule' AND c.name IN ('notGraded', 'incomplete', 'makeUp', 'notEnrolled'))
    OR (t.name = 'Week' AND c.name IN ('StartWeek', 'ForcedVacation'))
    OR (t.name = 'Service' AND c.name IN ('CountsForVMTHWeeks', 'SA_Service', 'LA_Service', 'Intensive',
        'Approval', 'SummerUnderclass', 'SummerVisiting', 'EligForECWeekend', 'Active', 'Requestable',
        'RateCrowding'))
    OR (t.name = 'Didactic' AND c.name = 'active')
    OR (t.name = 'Status' AND c.name IN ('PublishSchedule', 'DefaultGradYear', 'DefaultSelectionYear'))
    OR (t.name = 'externalRequest' AND c.name = 'returning')
    OR (t.name = 'ClinicalEmphasis' AND c.name = 'Active')
ORDER BY t.name, c.name, st.name;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.DF_studentSchedule_notEnrolled') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.studentSchedule
        ADD CONSTRAINT DF_studentSchedule_notEnrolled DEFAULT ((0)) FOR notEnrolled;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_CountsForVMTHWeeks') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_CountsForVMTHWeeks DEFAULT ((0)) FOR CountsForVMTHWeeks;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_SA_Service') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_SA_Service DEFAULT ((0)) FOR SA_Service;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_LA_Service') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_LA_Service DEFAULT ((0)) FOR LA_Service;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_Intensive') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_Intensive DEFAULT ((0)) FOR Intensive;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_Approval') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_Approval DEFAULT ((0)) FOR Approval;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_SummerUnderclass') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_SummerUnderclass DEFAULT ((0)) FOR SummerUnderclass;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_SummerVisiting') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_SummerVisiting DEFAULT ((0)) FOR SummerVisiting;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_EligForECWeekend') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_EligForECWeekend DEFAULT ((0)) FOR EligForECWeekend;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_Requestable') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_Requestable DEFAULT ((0)) FOR Requestable;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_RateCrowding') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_RateCrowding DEFAULT ((0)) FOR RateCrowding;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_Active') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_Active DEFAULT ((0)) FOR Active;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Week_StartWeek') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Week
        ADD CONSTRAINT DF_Week_StartWeek DEFAULT ((0)) FOR StartWeek;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Week_ForcedVacation') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Week
        ADD CONSTRAINT DF_Week_ForcedVacation DEFAULT ((0)) FOR ForcedVacation;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Status_PublishSchedule') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Status
        ADD CONSTRAINT DF_Status_PublishSchedule DEFAULT ((0)) FOR PublishSchedule;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Status_DefaultSelectionYear') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Status
        ADD CONSTRAINT DF_Status_DefaultSelectionYear DEFAULT ((0)) FOR DefaultSelectionYear;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_externalRequest_returning') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.externalRequest
        ADD CONSTRAINT DF_externalRequest_returning DEFAULT ((0)) FOR returning;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Didactic_active') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Didactic
        ADD CONSTRAINT DF_Didactic_active DEFAULT ((1)) FOR active;

UPDATE ss
SET
    ss.notGraded = ISNULL(ss.notGraded, 0),
    ss.incomplete = ISNULL(ss.incomplete, 0),
    ss.makeUp = ISNULL(ss.makeUp, 0),
    ss.notEnrolled = ISNULL(ss.notEnrolled, 0)
OUTPUT
    deleted.studentSchedule_ID,
    deleted.notGraded,
    deleted.incomplete,
    deleted.makeUp,
    deleted.notEnrolled
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.notGraded IS NULL
    OR ss.incomplete IS NULL
    OR ss.makeUp IS NULL
    OR ss.notEnrolled IS NULL;

UPDATE w
SET
    w.StartWeek = ISNULL(w.StartWeek, 0),
    w.ForcedVacation = ISNULL(w.ForcedVacation, 0)
OUTPUT
    deleted.Week_ID,
    deleted.StartWeek,
    deleted.ForcedVacation
FROM ClinicalScheduler.dbo.Week AS w
WHERE w.StartWeek IS NULL
    OR w.ForcedVacation IS NULL;

UPDATE s
SET
    s.CountsForVMTHWeeks = ISNULL(s.CountsForVMTHWeeks, 0),
    s.SA_Service = ISNULL(s.SA_Service, 0),
    s.LA_Service = ISNULL(s.LA_Service, 0),
    s.Intensive = ISNULL(s.Intensive, 0),
    s.Approval = ISNULL(s.Approval, 0),
    s.SummerUnderclass = ISNULL(s.SummerUnderclass, 0),
    s.SummerVisiting = ISNULL(s.SummerVisiting, 0),
    s.EligForECWeekend = ISNULL(s.EligForECWeekend, 0),
    s.Active = ISNULL(s.Active, 0),
    s.Requestable = ISNULL(s.Requestable, 0),
    s.RateCrowding = ISNULL(s.RateCrowding, 0)
OUTPUT
    deleted.Service_ID,
    deleted.CountsForVMTHWeeks,
    deleted.SA_Service,
    deleted.LA_Service,
    deleted.Intensive,
    deleted.Approval,
    deleted.SummerUnderclass,
    deleted.SummerVisiting,
    deleted.EligForECWeekend,
    deleted.Active,
    deleted.Requestable,
    deleted.RateCrowding
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.CountsForVMTHWeeks IS NULL
    OR s.SA_Service IS NULL
    OR s.LA_Service IS NULL
    OR s.Intensive IS NULL
    OR s.Approval IS NULL
    OR s.SummerUnderclass IS NULL
    OR s.SummerVisiting IS NULL
    OR s.EligForECWeekend IS NULL
    OR s.Active IS NULL
    OR s.Requestable IS NULL
    OR s.RateCrowding IS NULL;

UPDATE st
SET
    st.PublishSchedule = ISNULL(st.PublishSchedule, 0),
    st.DefaultGradYear = ISNULL(st.DefaultGradYear, 0),
    st.DefaultSelectionYear = ISNULL(st.DefaultSelectionYear, 0)
OUTPUT
    deleted.GradYear,
    deleted.PublishSchedule,
    deleted.DefaultGradYear,
    deleted.DefaultSelectionYear
FROM ClinicalScheduler.dbo.Status AS st
WHERE st.PublishSchedule IS NULL
    OR st.DefaultGradYear IS NULL
    OR st.DefaultSelectionYear IS NULL;

UPDATE er
SET er.returning = 0
OUTPUT
    deleted.externalRequestId,
    deleted.returning
FROM ClinicalScheduler.dbo.externalRequest AS er
WHERE er.returning IS NULL;

UPDATE ce
SET ce.Active = 0
OUTPUT
    deleted.ClinicalEmphasis_ID,
    deleted.Active
FROM ClinicalScheduler.dbo.ClinicalEmphasis AS ce
WHERE ce.Active IS NULL;

UPDATE d
SET d.active = 1
OUTPUT
    deleted.Didactic_ID,
    deleted.active
FROM ClinicalScheduler.dbo.Didactic AS d
WHERE d.active IS NULL;

-- Skipped once all 23 flags are NOT NULL.
IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.sys.columns AS c
    INNER JOIN ClinicalScheduler.sys.tables AS t
        ON t.object_id = c.object_id
    WHERE c.is_nullable = 1
        AND ((t.name = 'studentSchedule' AND c.name IN ('notGraded', 'incomplete', 'makeUp', 'notEnrolled'))
            OR (t.name = 'Week' AND c.name IN ('StartWeek', 'ForcedVacation'))
            OR (t.name = 'Service' AND c.name IN ('CountsForVMTHWeeks', 'SA_Service', 'LA_Service', 'Intensive',
                'Approval', 'SummerUnderclass', 'SummerVisiting', 'EligForECWeekend', 'Active', 'Requestable',
                'RateCrowding'))
            OR (t.name = 'Didactic' AND c.name = 'active')
            OR (t.name = 'Status' AND c.name IN ('PublishSchedule', 'DefaultGradYear', 'DefaultSelectionYear'))
            OR (t.name = 'externalRequest' AND c.name = 'returning')
            OR (t.name = 'ClinicalEmphasis' AND c.name = 'Active'))
)
BEGIN
    DROP INDEX IX_Rot_ID ON ClinicalScheduler.dbo.studentSchedule;
    DROP INDEX IX_ClinicalEmphasis_Active ON ClinicalScheduler.dbo.ClinicalEmphasis;

    ALTER TABLE ClinicalScheduler.dbo.studentSchedule ALTER COLUMN notGraded bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.studentSchedule ALTER COLUMN incomplete bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.studentSchedule ALTER COLUMN makeUp bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.studentSchedule ALTER COLUMN notEnrolled bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Week ALTER COLUMN StartWeek bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN CountsForVMTHWeeks bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN SA_Service bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN LA_Service bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Didactic ALTER COLUMN active bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Week ALTER COLUMN ForcedVacation bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN Intensive bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN Approval bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN SummerUnderclass bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN SummerVisiting bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN EligForECWeekend bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN Active bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN Requestable bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN RateCrowding bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Status ALTER COLUMN PublishSchedule bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Status ALTER COLUMN DefaultGradYear bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.Status ALTER COLUMN DefaultSelectionYear bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.externalRequest ALTER COLUMN returning bit NOT NULL;
    ALTER TABLE ClinicalScheduler.dbo.ClinicalEmphasis ALTER COLUMN Active bit NOT NULL;

    CREATE NONCLUSTERED INDEX IX_Rot_ID ON ClinicalScheduler.dbo.studentSchedule (Rot_ID ASC)
        INCLUDE (studentSchedule_ID, Mothra_ID, Week_ID, notGraded, incomplete, makeUp, notEnrolled);

    CREATE NONCLUSTERED INDEX IX_ClinicalEmphasis_Active ON ClinicalScheduler.dbo.ClinicalEmphasis (Active ASC);
END;

-- @verify
-- Every flag should have IsNullable 0. DefaultDefinition should be ((1)) for Didactic.active and
-- ((0)) for every other flag.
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
WHERE (t.name = 'studentSchedule' AND c.name IN ('notGraded', 'incomplete', 'makeUp', 'notEnrolled'))
    OR (t.name = 'Week' AND c.name IN ('StartWeek', 'ForcedVacation'))
    OR (t.name = 'Service' AND c.name IN ('CountsForVMTHWeeks', 'SA_Service', 'LA_Service', 'Intensive',
        'Approval', 'SummerUnderclass', 'SummerVisiting', 'EligForECWeekend', 'Active', 'Requestable',
        'RateCrowding'))
    OR (t.name = 'Didactic' AND c.name = 'active')
    OR (t.name = 'Status' AND c.name IN ('PublishSchedule', 'DefaultGradYear', 'DefaultSelectionYear'))
    OR (t.name = 'externalRequest' AND c.name = 'returning')
    OR (t.name = 'ClinicalEmphasis' AND c.name = 'Active')
ORDER BY t.name, c.column_id;

-- Columns of IX_Rot_ID: should be 8 (Rot_ID and 7 included).
SELECT COUNT(*) AS IxRotIdColumns
FROM ClinicalScheduler.sys.index_columns AS ic
INNER JOIN ClinicalScheduler.sys.indexes AS i
    ON i.object_id = ic.object_id
    AND i.index_id = ic.index_id
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = i.object_id
WHERE t.name = 'studentSchedule'
    AND i.name = 'IX_Rot_ID';

-- Columns of IX_ClinicalEmphasis_Active: should be 1 (Active).
SELECT COUNT(*) AS IxClinicalEmphasisActiveColumns
FROM ClinicalScheduler.sys.index_columns AS ic
INNER JOIN ClinicalScheduler.sys.indexes AS i
    ON i.object_id = ic.object_id
    AND i.index_id = ic.index_id
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = i.object_id
WHERE t.name = 'ClinicalEmphasis'
    AND i.name = 'IX_ClinicalEmphasis_Active';
