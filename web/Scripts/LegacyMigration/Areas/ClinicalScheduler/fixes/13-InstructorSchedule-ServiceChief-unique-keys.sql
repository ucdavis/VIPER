/*
InstructorSchedule, ServiceChief: add unique constraints on their natural keys.

  - InstructorSchedule: one row per clinician, rotation and week.
  - ServiceChief: one row per chief and service.

Run this fix only after CF's duplicate checks are deployed: the clinician add in CFC/Instructors.cfc
returns the existing row, and the chief add in CFC/Service.cfc inserts only if the chief isn't
listed. Before those changes, CF adds duplicates, and the constraints would turn those adds into
error pages. Two adds of the same row at the same moment can still pass CF's check, and then the
second gets an error page. VIPER 2's clinician scheduler already checks for duplicates and handles
a unique-key error as "already scheduled". The Brain reads InstructorSchedule but doesn't write it.

Fixes 01 (InstructorSchedule merge) and 03 (ServiceChief duplicates) must run first, and again
right before this fix if CF added rows in between. The preview counts duplicate groups the way
the constraints compare them (case-insensitive, trailing spaces ignored). Any count above 0 makes
the apply fail on that table, and then nothing is committed. A second run skips any constraint
that already exists. The dry run locks both tables until it rolls back, and CF pages that use
them wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 13-InstructorSchedule-ServiceChief-unique-keys [apply]

CF pages to check, after:
  - A rotation's clinician schedule: add a clinician to a week, then add the same clinician to the
    same week again. The second add should change nothing and show no error.
  - Manage > Services, a service page: add a chief who is already listed. The chief should be
    listed once, with no error.
*/

-- @safeText: TableName, ConstraintName, ColumnName

-- @preview
-- Duplicate groups per table. Should be 0 on both lines.
SELECT 'InstructorSchedule' AS TableName, COUNT(*) AS DuplicateGroups
FROM (
    SELECT isch.Mothra_ID
    FROM ClinicalScheduler.dbo.InstructorSchedule AS isch
    GROUP BY isch.Mothra_ID, isch.Rot_ID, isch.Week_ID
    HAVING COUNT(*) > 1
) AS g
UNION ALL
SELECT 'ServiceChief', COUNT(*)
FROM (
    SELECT sc.MothraID
    FROM ClinicalScheduler.dbo.ServiceChief AS sc
    GROUP BY sc.MothraID, sc.serviceID
    HAVING COUNT(*) > 1
) AS g;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.UQ_InstructorSchedule_MothraID_RotID_WeekID') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.InstructorSchedule
        ADD CONSTRAINT UQ_InstructorSchedule_MothraID_RotID_WeekID UNIQUE (Mothra_ID, Rot_ID, Week_ID);

IF OBJECT_ID('ClinicalScheduler.dbo.UQ_ServiceChief_MothraID_ServiceID') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ServiceChief
        ADD CONSTRAINT UQ_ServiceChief_MothraID_ServiceID UNIQUE (MothraID, serviceID);

-- @verify
-- One line per key column of the two constraints, in key order: 5 lines.
SELECT
    t.name AS TableName,
    kc.name AS ConstraintName,
    ic.key_ordinal AS KeyOrder,
    c.name AS ColumnName
FROM ClinicalScheduler.sys.key_constraints AS kc
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = kc.parent_object_id
INNER JOIN ClinicalScheduler.sys.index_columns AS ic
    ON ic.object_id = kc.parent_object_id
    AND ic.index_id = kc.unique_index_id
INNER JOIN ClinicalScheduler.sys.columns AS c
    ON c.object_id = ic.object_id
    AND c.column_id = ic.column_id
WHERE kc.name IN (
    'UQ_InstructorSchedule_MothraID_RotID_WeekID',
    'UQ_ServiceChief_MothraID_ServiceID'
)
ORDER BY t.name, ic.key_ordinal;
