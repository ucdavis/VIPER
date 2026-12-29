/*
StudentCoreServices, ServiceRequest, RotationWeeklyPref: add unique constraints on their natural keys.

  - StudentCoreServices: one service per student, grad year and core requirement.
  - ServiceRequest: one request per student, service and grad year.
  - RotationWeeklyPref: one set of weekly preferences per rotation and week.

Each CF page that writes these tables already avoids duplicates. The student form deletes the
student's core services for the grad year before inserting them again
(studentSelection/processForms.cfc), the request save updates a student's existing request instead
of adding one (CFC/StudentSelection.cfc, setStudentSelections), and the grad-year rollover adds only
the weeks a rotation doesn't have yet (manage/processForms.cfc). studentSchedule should get its
constraint in a later file, since the Brain-schedule import can insert the same row twice.

Run it after fix 08. Fix 08 changes ServiceRequest.Mothra_ID to varchar(8) and fails if the
ServiceRequest constraint already exists.

The preview counts duplicate groups per table, compared the way the constraint compares them (the
column's case-insensitive collation, trailing spaces ignored). Any count above 0 makes the apply
fail on that table, and then nothing is committed. A second run skips any constraint that already
exists. The dry run locks the three tables against reads and writes until it rolls back,
and CF pages that use them wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 09-unique-natural-keys [apply]

CF pages to check, after:
  - As a student (Impersonate in the left nav): the student selection form (studentSelection),
    saved twice with changes to the core services and requests. Both saves should succeed.
*/

-- @safeText: TableName, ConstraintName, ColumnName

-- @preview
-- Duplicate groups per table. Should be 0 on every line.
SELECT 'StudentCoreServices' AS TableName, COUNT(*) AS DuplicateGroups
FROM (
    SELECT scs.Mothra_ID
    FROM ClinicalScheduler.dbo.StudentCoreServices AS scs
    GROUP BY scs.Mothra_ID, scs.Gradyear, scs.Core_ID
    HAVING COUNT(*) > 1
) AS g
UNION ALL
SELECT 'ServiceRequest', COUNT(*)
FROM (
    SELECT sr.Mothra_ID
    FROM ClinicalScheduler.dbo.ServiceRequest AS sr
    GROUP BY sr.Mothra_ID, sr.Service_ID, sr.GradYear
    HAVING COUNT(*) > 1
) AS g
UNION ALL
SELECT 'RotationWeeklyPref', COUNT(*)
FROM (
    SELECT rwp.Rot_ID
    FROM ClinicalScheduler.dbo.RotationWeeklyPref AS rwp
    GROUP BY rwp.Rot_ID, rwp.Week_ID
    HAVING COUNT(*) > 1
) AS g;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.UQ_StudentCoreServices_MothraID_GradYear_CoreID') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.StudentCoreServices
        ADD CONSTRAINT UQ_StudentCoreServices_MothraID_GradYear_CoreID UNIQUE (Mothra_ID, Gradyear, Core_ID);

IF OBJECT_ID('ClinicalScheduler.dbo.UQ_ServiceRequest_MothraID_ServiceID_GradYear') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ServiceRequest
        ADD CONSTRAINT UQ_ServiceRequest_MothraID_ServiceID_GradYear UNIQUE (Mothra_ID, Service_ID, GradYear);

IF OBJECT_ID('ClinicalScheduler.dbo.UQ_RotationWeeklyPref_RotID_WeekID') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.RotationWeeklyPref
        ADD CONSTRAINT UQ_RotationWeeklyPref_RotID_WeekID UNIQUE (Rot_ID, Week_ID);

-- @verify
-- One line per key column of the three constraints, in key order: 8 lines.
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
    'UQ_StudentCoreServices_MothraID_GradYear_CoreID',
    'UQ_ServiceRequest_MothraID_ServiceID_GradYear',
    'UQ_RotationWeeklyPref_RotID_WeekID'
)
ORDER BY t.name, ic.key_ordinal;
