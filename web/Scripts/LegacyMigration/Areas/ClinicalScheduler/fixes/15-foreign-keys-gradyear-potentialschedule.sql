/*
Add foreign keys that the legacy database lacks, checked against every existing row.

  - Every GradYear column to Status (GradYear), on 19 tables. Track, StudentTrack, HolidayCrew,
    StudentHolidayCrew and the manualPrescheduleItemBK_2022_12_30 backup get no key, since they
    aren't migrated and Track and StudentTrack hold years with no Status row.
  - PotentialScheduleDetail Schedule_ID, Rot_ID and Week_ID to PotentialSchedule, Rotation and Week.
  - studentSchedule.potentialScheduleID to PotentialSchedule, with ON DELETE SET NULL.

ExternalStudent.gradYear is numeric(18,0), and a key needs the same type as Status.GradYear, so the
fix changes it to int first. CF's externalStudents.cfc already sends it as an integer. The column
has no index or constraint.

Run it after fixes 05 and 08. Before fix 05, studentSchedule holds a 2023 batch of rows with
potentialScheduleID 0, and the studentSchedule key fails on them with error 547. Fix 08 makes
StudentDidactic.GradYear NOT NULL, and that change may fail once this fix's key on the column
exists.

Nothing deletes Status, Rotation or Week rows. CF's rollover and Manage > Year settings save write
the Status row before any other row for that year. CF's staff pages also accept a year from
URL.GradYear without checking it, and a save for a year with no Status row would fail on these
keys with an error page. The Brain deletes PotentialScheduleDetail rows
before their PotentialSchedule row, and inserts details only for a schedule that already exists.
The Brain's cleanup deletes every schedule that is neither accepted nor archived, which includes
one that CF un-accepted after its import. ON DELETE SET NULL lets that delete succeed and clears
potentialScheduleID on the imported studentSchedule rows. A Brain run for a grad year with no
Status row fails on the PotentialSchedule key.

usp_compact_potentialScheduleDetail_ids rebuilds only the PotentialScheduleDetail_ID column and
primary key, which no key in this fix uses. usp_snapshot_for_brain truncates SNAP_ tables, which
these keys allow, since no key references a SNAP_ table.

The preview counts the rows that each key would reject. All counts should be 0, and any other
count makes the apply fail with nothing committed. ALTER TABLE reports no row count, so the runner
always asks for confirmation before applying. The dry run locks the 21 tables that get a key, and
the four tables they reference, until it rolls back. CF pages and a Brain run that use them wait
for that time. Don't run it during a Brain run.

A second run skips the type change once ExternalStudent.gradYear is int, and skips any key that
already exists.

Run with: RunFix.bat ClinicalScheduler <Environment> 15-foreign-keys-gradyear-potentialschedule [apply]

CF pages to check, after:
  - Manage > Year settings: save a year's settings.
  - External students: add one, then edit it.
*/

-- @safeText: TableName, ColumnName, ReferencedTableName, ForeignKeyName, TypeName

-- @preview
-- Rows each new key would reject. All counts should be 0.
SELECT 'AdminAudit' AS TableName, 'gradYear' AS ColumnName, 'Status' AS ReferencedTableName, COUNT(*) AS OrphanRows
FROM ClinicalScheduler.dbo.AdminAudit AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE c.gradYear IS NOT NULL AND p.GradYear IS NULL
UNION ALL
SELECT 'Didactic', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.Didactic AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'EvolutionRunStat', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.EvolutionRunStat AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'ExternalStudent', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.ExternalStudent AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'externalRequest', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.externalRequest AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'externalRequestAudit', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.externalRequestAudit AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'ManualPreScheduleItem', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.ManualPreScheduleItem AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'PotentialSchedule', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.PotentialSchedule AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'rescheduleRank', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.rescheduleRank AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'ScheduleAudit', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.ScheduleAudit AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE c.gradYear IS NOT NULL AND p.GradYear IS NULL
UNION ALL
SELECT 'ServiceRequest', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.ServiceRequest AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'SNAP_ManualPreScheduleItem', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'SNAP_ServiceRequest', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.SNAP_ServiceRequest AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'StreamEmphasis', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.StreamEmphasis AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'StudentCoreServices', 'Gradyear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.StudentCoreServices AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.Gradyear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'StudentDidactic', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.StudentDidactic AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE c.GradYear IS NOT NULL AND p.GradYear IS NULL
UNION ALL
SELECT 'StudentPrimaryEmphasis', 'GradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.StudentPrimaryEmphasis AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.GradYear
WHERE c.GradYear IS NOT NULL AND p.GradYear IS NULL
UNION ALL
SELECT 'visitor', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.visitor AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'weekGradYear', 'gradYear', 'Status', COUNT(*)
FROM ClinicalScheduler.dbo.weekGradYear AS c
LEFT JOIN ClinicalScheduler.dbo.Status AS p ON p.GradYear = c.gradYear
WHERE p.GradYear IS NULL
UNION ALL
SELECT 'PotentialScheduleDetail', 'Schedule_ID', 'PotentialSchedule', COUNT(*)
FROM ClinicalScheduler.dbo.PotentialScheduleDetail AS c
LEFT JOIN ClinicalScheduler.dbo.PotentialSchedule AS p ON p.Schedule_ID = c.Schedule_ID
WHERE p.Schedule_ID IS NULL
UNION ALL
SELECT 'PotentialScheduleDetail', 'Rot_ID', 'Rotation', COUNT(*)
FROM ClinicalScheduler.dbo.PotentialScheduleDetail AS c
LEFT JOIN ClinicalScheduler.dbo.Rotation AS p ON p.Rot_ID = c.Rot_ID
WHERE p.Rot_ID IS NULL
UNION ALL
SELECT 'PotentialScheduleDetail', 'Week_ID', 'Week', COUNT(*)
FROM ClinicalScheduler.dbo.PotentialScheduleDetail AS c
LEFT JOIN ClinicalScheduler.dbo.Week AS p ON p.Week_ID = c.Week_ID
WHERE p.Week_ID IS NULL
UNION ALL
SELECT 'studentSchedule', 'potentialScheduleID', 'PotentialSchedule', COUNT(*)
FROM ClinicalScheduler.dbo.studentSchedule AS c
LEFT JOIN ClinicalScheduler.dbo.PotentialSchedule AS p ON p.Schedule_ID = c.potentialScheduleID
WHERE c.potentialScheduleID IS NOT NULL AND p.Schedule_ID IS NULL;

-- ExternalStudent.gradYear values outside the int range. Should be 0.
SELECT COUNT(*) AS GradYearsOutsideIntRange
FROM ClinicalScheduler.dbo.ExternalStudent AS es
WHERE es.gradYear < -2147483648 OR es.gradYear > 2147483647;

-- @apply
IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.sys.columns AS c
    INNER JOIN ClinicalScheduler.sys.types AS ty
        ON ty.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID('ClinicalScheduler.dbo.ExternalStudent')
        AND c.name = 'gradYear'
        AND ty.name <> 'int'
)
    ALTER TABLE ClinicalScheduler.dbo.ExternalStudent ALTER COLUMN gradYear int NOT NULL;

IF OBJECT_ID('ClinicalScheduler.dbo.FK_AdminAudit_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.AdminAudit WITH CHECK ADD CONSTRAINT FK_AdminAudit_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_Didactic_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Didactic WITH CHECK ADD CONSTRAINT FK_Didactic_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_EvolutionRunStat_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.EvolutionRunStat WITH CHECK ADD CONSTRAINT FK_EvolutionRunStat_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_ExternalStudent_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ExternalStudent WITH CHECK ADD CONSTRAINT FK_ExternalStudent_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_externalRequest_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.externalRequest WITH CHECK ADD CONSTRAINT FK_externalRequest_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_externalRequestAudit_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.externalRequestAudit WITH CHECK ADD CONSTRAINT FK_externalRequestAudit_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_ManualPreScheduleItem_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ManualPreScheduleItem WITH CHECK ADD CONSTRAINT FK_ManualPreScheduleItem_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_PotentialSchedule_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.PotentialSchedule WITH CHECK ADD CONSTRAINT FK_PotentialSchedule_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_rescheduleRank_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.rescheduleRank WITH CHECK ADD CONSTRAINT FK_rescheduleRank_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_ScheduleAudit_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ScheduleAudit WITH CHECK ADD CONSTRAINT FK_ScheduleAudit_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_ServiceRequest_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.ServiceRequest WITH CHECK ADD CONSTRAINT FK_ServiceRequest_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_SNAP_ManualPreScheduleItem_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem WITH CHECK ADD CONSTRAINT FK_SNAP_ManualPreScheduleItem_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_SNAP_ServiceRequest_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequest WITH CHECK ADD CONSTRAINT FK_SNAP_ServiceRequest_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_StreamEmphasis_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.StreamEmphasis WITH CHECK ADD CONSTRAINT FK_StreamEmphasis_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_StudentCoreServices_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.StudentCoreServices WITH CHECK ADD CONSTRAINT FK_StudentCoreServices_Status
        FOREIGN KEY (Gradyear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_StudentDidactic_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.StudentDidactic WITH CHECK ADD CONSTRAINT FK_StudentDidactic_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_StudentPrimaryEmphasis_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.StudentPrimaryEmphasis WITH CHECK ADD CONSTRAINT FK_StudentPrimaryEmphasis_Status
        FOREIGN KEY (GradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_visitor_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.visitor WITH CHECK ADD CONSTRAINT FK_visitor_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_weekGradYear_Status') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.weekGradYear WITH CHECK ADD CONSTRAINT FK_weekGradYear_Status
        FOREIGN KEY (gradYear) REFERENCES ClinicalScheduler.dbo.Status (GradYear);

IF OBJECT_ID('ClinicalScheduler.dbo.FK_PotentialScheduleDetail_PotentialSchedule') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.PotentialScheduleDetail WITH CHECK ADD CONSTRAINT FK_PotentialScheduleDetail_PotentialSchedule
        FOREIGN KEY (Schedule_ID) REFERENCES ClinicalScheduler.dbo.PotentialSchedule (Schedule_ID);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_PotentialScheduleDetail_Rotation') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.PotentialScheduleDetail WITH CHECK ADD CONSTRAINT FK_PotentialScheduleDetail_Rotation
        FOREIGN KEY (Rot_ID) REFERENCES ClinicalScheduler.dbo.Rotation (Rot_ID);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_PotentialScheduleDetail_Week') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.PotentialScheduleDetail WITH CHECK ADD CONSTRAINT FK_PotentialScheduleDetail_Week
        FOREIGN KEY (Week_ID) REFERENCES ClinicalScheduler.dbo.Week (Week_ID);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_studentSchedule_PotentialSchedule') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.studentSchedule WITH CHECK ADD CONSTRAINT FK_studentSchedule_PotentialSchedule
        FOREIGN KEY (potentialScheduleID) REFERENCES ClinicalScheduler.dbo.PotentialSchedule (Schedule_ID)
        ON DELETE SET NULL;

-- @verify
-- KeysFound should be 23 and KeysUntrusted 0. SetNullKeys should be 1 (studentSchedule).
SELECT
    COUNT(fk.object_id) AS KeysFound,
    SUM(CASE WHEN fk.is_not_trusted = 1 OR fk.is_disabled = 1 THEN 1 ELSE 0 END) AS KeysUntrusted,
    SUM(CASE WHEN fk.delete_referential_action_desc = 'SET_NULL' THEN 1 ELSE 0 END) AS SetNullKeys
FROM ClinicalScheduler.sys.foreign_keys AS fk
WHERE fk.name IN (
    'FK_AdminAudit_Status', 'FK_Didactic_Status', 'FK_EvolutionRunStat_Status',
    'FK_ExternalStudent_Status', 'FK_externalRequest_Status', 'FK_externalRequestAudit_Status',
    'FK_ManualPreScheduleItem_Status', 'FK_PotentialSchedule_Status', 'FK_rescheduleRank_Status',
    'FK_ScheduleAudit_Status', 'FK_ServiceRequest_Status', 'FK_SNAP_ManualPreScheduleItem_Status',
    'FK_SNAP_ServiceRequest_Status', 'FK_StreamEmphasis_Status', 'FK_StudentCoreServices_Status',
    'FK_StudentDidactic_Status', 'FK_StudentPrimaryEmphasis_Status', 'FK_visitor_Status',
    'FK_weekGradYear_Status', 'FK_PotentialScheduleDetail_PotentialSchedule',
    'FK_PotentialScheduleDetail_Rotation', 'FK_PotentialScheduleDetail_Week',
    'FK_studentSchedule_PotentialSchedule'
);

-- ExternalStudent.gradYear should be int, not nullable.
SELECT ty.name AS TypeName, c.is_nullable AS IsNullable
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.types AS ty
    ON ty.user_type_id = c.user_type_id
WHERE c.object_id = OBJECT_ID('ClinicalScheduler.dbo.ExternalStudent')
    AND c.name = 'gradYear';
