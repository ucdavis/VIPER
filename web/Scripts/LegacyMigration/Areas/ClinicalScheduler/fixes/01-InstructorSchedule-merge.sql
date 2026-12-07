/*
InstructorSchedule: merge rows that share (Mothra_ID, Rot_ID, Week_ID).

In each group, the lowest InstructorSchedule_ID is kept. It takes the group's highest evaluator flag
and the group's first non-empty role by ID, and the other rows are deleted. Modified_by and
Modified_date stay as they are. Each merged group gets one ScheduleAudit row with action
"Duplicate Cleanup", area "Clinicians", and modBy set to the person running the fix (@RunBy, from
the runner). A second run finds no groups and changes nothing. The old CF clinician page keeps
adding groups, so the fix should run again before the final migration.

Nothing stores InstructorSchedule_ID. The public calendar feed uses it as the event UID, and
keeping the lowest ID keeps the surviving events' UIDs.

Run with: RunFix.bat ClinicalScheduler <Environment> 01-InstructorSchedule-merge [apply]

CF pages to check for a few sample groups from the preview, before and after (set the scheduler's
grad year to the week's year first):
  - CfPage in the preview: the rotation's clinician schedule. The page lists each clinician once per
    week even when they have duplicate rows. Setting them as primary evaluator stops with "2 records
    exist ..." before the fix and works after it.
  - Reports > "Clinician Schedule" > the clinician (/clinicalscheduler/schedule/default.cfm?page=clinician&mothraID=...).
  - Reports > the missing roles page (/clinicalscheduler/manage/default.cfm?page=missingRoles), for RoleDiffers groups.
  - VIPER 2 Schedule by Rotation, for the rotation and week.
  - After the fix only: the "Duplicate Cleanup" rows in CF's audit trail (Reports > "View schedule
    audit trail", Area "Clinician Schedules") and in VIPER 2's clinician audit views for the rotation
    and week.
*/

-- @safeText: GroupKind, FixAction, Change, Mothra_ID, mothraID, modBy, Modified_by, Rot_Abbrev, role, NewRole, OldRole, area, action, CfPage

-- @preview
-- One line per row in a duplicate group, with what the fix does to it. GroupKind helps pick samples:
-- EvaluatorDiffers, RoleDiffers, AuditOnly (rows differ only in Modified_by or Modified_date)
-- and ExactCopy.
WITH groupStats AS (
    SELECT
        i.Mothra_ID,
        i.Rot_ID,
        i.Week_ID,
        MIN(i.InstructorSchedule_ID) AS KeepId,
        MIN(CAST(i.evaluator AS int)) AS MinEvaluator,
        MAX(CAST(i.evaluator AS int)) AS MaxEvaluator,
        COUNT(DISTINCT ISNULL(LTRIM(RTRIM(i.role)), '')) AS RoleVariants,
        COUNT(DISTINCT ISNULL(i.Modified_by, '')) AS ModifiedByVariants,
        COUNT(DISTINCT ISNULL(i.Modified_date, '19000101')) AS ModifiedDateVariants
    FROM ClinicalScheduler.dbo.InstructorSchedule AS i
    GROUP BY i.Mothra_ID, i.Rot_ID, i.Week_ID
    HAVING COUNT(*) > 1
),
groupPlan AS (
    SELECT
        gs.Mothra_ID,
        gs.Rot_ID,
        gs.Week_ID,
        gs.KeepId,
        CAST(gs.MaxEvaluator AS bit) AS NewEvaluator,
        COALESCE(fr.role, k.role) AS NewRole,
        CASE
            WHEN gs.MinEvaluator <> gs.MaxEvaluator THEN 'EvaluatorDiffers'
            WHEN gs.RoleVariants > 1 THEN 'RoleDiffers'
            WHEN gs.ModifiedByVariants > 1 OR gs.ModifiedDateVariants > 1 THEN 'AuditOnly'
            ELSE 'ExactCopy'
        END AS GroupKind
    FROM groupStats AS gs
    INNER JOIN ClinicalScheduler.dbo.InstructorSchedule AS k
        ON k.InstructorSchedule_ID = gs.KeepId
    OUTER APPLY (
        SELECT TOP (1) r.role
        FROM ClinicalScheduler.dbo.InstructorSchedule AS r
        WHERE r.Mothra_ID = gs.Mothra_ID
            AND r.Rot_ID = gs.Rot_ID
            AND r.Week_ID = gs.Week_ID
            AND LTRIM(RTRIM(ISNULL(r.role, ''))) <> ''
        ORDER BY r.InstructorSchedule_ID
    ) AS fr
),
rowPlan AS (
    SELECT
        gp.GroupKind,
        i.Mothra_ID,
        i.Rot_ID,
        i.Week_ID,
        i.InstructorSchedule_ID,
        i.evaluator,
        i.role,
        i.Modified_by,
        i.Modified_date,
        CASE WHEN i.InstructorSchedule_ID = gp.KeepId THEN 'Keep' ELSE 'Delete' END AS FixAction,
        CASE WHEN i.InstructorSchedule_ID = gp.KeepId THEN gp.NewEvaluator END AS NewEvaluator,
        CASE WHEN i.InstructorSchedule_ID = gp.KeepId THEN gp.NewRole END AS NewRole
    FROM groupPlan AS gp
    INNER JOIN ClinicalScheduler.dbo.InstructorSchedule AS i
        ON i.Mothra_ID = gp.Mothra_ID
        AND i.Rot_ID = gp.Rot_ID
        AND i.Week_ID = gp.Week_ID
)
SELECT
    rp.GroupKind,
    rp.Mothra_ID,
    rp.Rot_ID,
    rot.Rot_Abbrev,
    rp.Week_ID,
    w.DateStart,
    rp.InstructorSchedule_ID,
    rp.FixAction,
    rp.evaluator,
    rp.NewEvaluator,
    rp.role,
    rp.NewRole,
    rp.Modified_by,
    rp.Modified_date,
    '/clinicalscheduler/schedule/default.cfm?page=rotationClinicians&rotID=' + CAST(rp.Rot_ID AS varchar(10)) AS CfPage
FROM rowPlan AS rp
LEFT JOIN ClinicalScheduler.dbo.Rotation AS rot
    ON rot.Rot_ID = rp.Rot_ID
LEFT JOIN ClinicalScheduler.dbo.Week AS w
    ON w.Week_ID = rp.Week_ID
ORDER BY rp.GroupKind, w.DateStart DESC, rp.Mothra_ID, rp.Rot_ID, rp.InstructorSchedule_ID;

-- @apply
-- Text columns use ClinicalScheduler's collation, since a table variable otherwise takes the
-- collation of the database the connection starts in.
DECLARE @Groups TABLE (
    Mothra_ID varchar(8) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    Rot_ID int NOT NULL,
    Week_ID int NOT NULL,
    KeepId int NOT NULL PRIMARY KEY,
    NewEvaluator bit NOT NULL,
    NewRole varchar(15) COLLATE SQL_Latin1_General_CP1_CI_AS NULL
);
DECLARE @AuditAction varchar(50) = 'Duplicate Cleanup';
DECLARE @RunAt datetime = GETDATE();

-- Duplicate groups found, with the row to keep and its merged evaluator flag and role.
-- UPDLOCK and HOLDLOCK block other writes to the table until the transaction ends, so CF can't
-- add a row to a group between reading the groups and deleting.
INSERT INTO @Groups (Mothra_ID, Rot_ID, Week_ID, KeepId, NewEvaluator, NewRole)
SELECT
    gs.Mothra_ID,
    gs.Rot_ID,
    gs.Week_ID,
    gs.KeepId,
    CAST(gs.MaxEvaluator AS bit),
    COALESCE(fr.role, k.role)
FROM (
    SELECT
        i.Mothra_ID,
        i.Rot_ID,
        i.Week_ID,
        MIN(i.InstructorSchedule_ID) AS KeepId,
        MAX(CAST(i.evaluator AS int)) AS MaxEvaluator
    FROM ClinicalScheduler.dbo.InstructorSchedule AS i WITH (UPDLOCK, HOLDLOCK)
    GROUP BY i.Mothra_ID, i.Rot_ID, i.Week_ID
    HAVING COUNT(*) > 1
) AS gs
INNER JOIN ClinicalScheduler.dbo.InstructorSchedule AS k
    ON k.InstructorSchedule_ID = gs.KeepId
OUTER APPLY (
    SELECT TOP (1) r.role
    FROM ClinicalScheduler.dbo.InstructorSchedule AS r
    WHERE r.Mothra_ID = gs.Mothra_ID
        AND r.Rot_ID = gs.Rot_ID
        AND r.Week_ID = gs.Week_ID
        AND LTRIM(RTRIM(ISNULL(r.role, ''))) <> ''
    ORDER BY r.InstructorSchedule_ID
) AS fr;

UPDATE i
SET
    i.evaluator = g.NewEvaluator,
    i.role = g.NewRole
OUTPUT
    'Updated' AS Change,
    inserted.InstructorSchedule_ID,
    inserted.Mothra_ID,
    inserted.Rot_ID,
    inserted.Week_ID,
    deleted.evaluator AS OldEvaluator,
    inserted.evaluator AS NewEvaluator,
    deleted.role AS OldRole,
    inserted.role AS NewRole
FROM ClinicalScheduler.dbo.InstructorSchedule AS i
INNER JOIN @Groups AS g
    ON g.KeepId = i.InstructorSchedule_ID
-- Update only retained rows whose evaluator or role differs from the merged values. Using EXCEPT
-- here allows us to update both NULL and non-NULL values cleanly.
WHERE EXISTS (
    SELECT i.evaluator, i.role
    EXCEPT
    SELECT g.NewEvaluator, g.NewRole
);

DELETE i
OUTPUT
    'Deleted' AS Change,
    deleted.InstructorSchedule_ID,
    deleted.Mothra_ID,
    deleted.Rot_ID,
    deleted.Week_ID,
    deleted.evaluator,
    deleted.role,
    deleted.Modified_by,
    deleted.Modified_date
FROM ClinicalScheduler.dbo.InstructorSchedule AS i
INNER JOIN @Groups AS g
    ON g.Mothra_ID = i.Mothra_ID
    AND g.Rot_ID = i.Rot_ID
    AND g.Week_ID = i.Week_ID
WHERE i.InstructorSchedule_ID > g.KeepId;

-- One audit row per merged group. gradYear stays NULL, as CF and VIPER 2 leave it.
INSERT INTO ClinicalScheduler.dbo.ScheduleAudit (mothraID, gradYear, week_ID, rot_ID, area, action, modBy, timestamp)
OUTPUT
    'Audited' AS Change,
    inserted.ScheduleAudit_ID,
    inserted.mothraID,
    inserted.rot_ID,
    inserted.week_ID,
    inserted.area,
    inserted.action,
    inserted.modBy,
    inserted.timestamp
SELECT
    g.Mothra_ID,
    NULL,
    g.Week_ID,
    g.Rot_ID,
    'Clinicians',
    @AuditAction,
    @RunBy,
    @RunAt
FROM @Groups AS g;

-- @verify
-- Groups left: should be 0 unless CF added a group since.
SELECT COUNT(*) AS GroupsLeft
FROM (
    SELECT i.Mothra_ID
    FROM ClinicalScheduler.dbo.InstructorSchedule AS i
    GROUP BY i.Mothra_ID, i.Rot_ID, i.Week_ID
    HAVING COUNT(*) > 1
) AS g;

-- One line per group the cleanup merged and its current row, found through the audit rows. RowsNow
-- should be 1, and evaluator and role should match the preview's NewEvaluator and NewRole. A group
-- with RowsNow 0 was removed in CF since; above 1, CF added it again.
WITH cleanupAudits AS (
    SELECT
        sa.ScheduleAudit_ID,
        sa.mothraID,
        sa.rot_ID,
        sa.week_ID,
        sa.modBy,
        sa.timestamp
    FROM ClinicalScheduler.dbo.ScheduleAudit AS sa
    WHERE sa.action = 'Duplicate Cleanup'
),
currentRows AS (
    SELECT
        ca.ScheduleAudit_ID,
        i.InstructorSchedule_ID,
        i.evaluator,
        i.role,
        i.Modified_by,
        i.Modified_date,
        COUNT(i.InstructorSchedule_ID) OVER (PARTITION BY ca.ScheduleAudit_ID) AS RowsNow
    FROM cleanupAudits AS ca
    LEFT JOIN ClinicalScheduler.dbo.InstructorSchedule AS i
        ON i.Mothra_ID = ca.mothraID
        AND i.Rot_ID = ca.rot_ID
        AND i.Week_ID = ca.week_ID
)
SELECT
    ca.timestamp AS CleanedAt,
    ca.modBy,
    ca.mothraID,
    ca.rot_ID,
    ca.week_ID,
    cr.RowsNow,
    cr.InstructorSchedule_ID,
    cr.evaluator,
    cr.role,
    cr.Modified_by,
    cr.Modified_date
FROM cleanupAudits AS ca
INNER JOIN currentRows AS cr
    ON cr.ScheduleAudit_ID = ca.ScheduleAudit_ID
ORDER BY ca.timestamp DESC, cr.RowsNow DESC, ca.mothraID, ca.rot_ID, ca.week_ID;
