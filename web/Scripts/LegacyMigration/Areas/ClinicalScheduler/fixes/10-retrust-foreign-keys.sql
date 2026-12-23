/*
Re-check the 37 untrusted foreign keys against their existing rows, so SQL Server marks them trusted.

SQL Server already checks every insert and update against these keys. Only the rows that existed
when each key was added were never checked, and the fix doesn't change what CF and the Brain can
write. The 37 keys are the ones untrusted on Production. A row without a parent makes its
statement fail, and then nothing is committed. A second run checks the rows again and changes
nothing.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying. The
dry run locks each table that holds one of the keys until it rolls back, and CF pages that use
those tables wait for that time.

The preview lists every foreign key that is untrusted or disabled when the fix runs.
RetrustedByThisFix is Yes for the 37 keys this fix names, and No for any other key, which the fix
leaves untrusted.

Run with: RunFix.bat ClinicalScheduler <Environment> 10-retrust-foreign-keys [apply]
*/

-- @safeText: TableName, ForeignKeyName, ReferencedTableName, RetrustedByThisFix

-- @preview
-- Untrusted or disabled foreign keys, and whether this fix re-trusts them.
SELECT
    t.name AS TableName,
    fk.name AS ForeignKeyName,
    rt.name AS ReferencedTableName,
    fk.is_disabled AS IsDisabled,
    CASE WHEN k.ForeignKeyName IS NULL THEN 'No' ELSE 'Yes' END AS RetrustedByThisFix
FROM ClinicalScheduler.sys.foreign_keys AS fk
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = fk.parent_object_id
INNER JOIN ClinicalScheduler.sys.tables AS rt
    ON rt.object_id = fk.referenced_object_id
LEFT JOIN (VALUES
    ('FK_Didactic_Week'), ('FK_Didactic_Week1'), ('FK_externalEmailSent_Week'),
    ('FK_InstructorSchedule_Rotation'), ('FK_InstructorSchedule_Week'),
    ('FK_link_Service_CoreService_Service'), ('FK_ManualPreScheduleItem_Rotation'),
    ('FK_ManualPreScheduleItem_Week'), ('FK_RequestSequence_Service'), ('FK_Rotation_Service'),
    ('FK_RotationWeeklyPref_Rotation'), ('FK_RotationWeeklyPref_Week'), ('FK_ScheduleAudit_Rotation'),
    ('FK_ScheduleAudit_Week'), ('FK_ServiceRequest_Service'), ('FK_ServiceRequestDetail_Rotation'),
    ('FK_ServiceRequestDetail_ServiceRequest'), ('FK_ServiceRequestDetail_Week'),
    ('FK_SNAP_ManualPreScheduleItem_Rotation'), ('FK_SNAP_ManualPreScheduleItem_Week'),
    ('FK_SNAP_RotationWeeklyPref_Rotation'), ('FK_SNAP_RotationWeeklyPref_Week'),
    ('FK_SNAP_ServiceRequest_Service'), ('FK_SNAP_ServiceRequestDetail_Rotation'),
    ('FK_SNAP_ServiceRequestDetail_ServiceRequest'), ('FK_SNAP_ServiceRequestDetail_Week'),
    ('FK_StreamEmphasis_Week'), ('FK_StreamEmphasis_Week1'), ('FK_StudentCoreServices_CoreService'),
    ('FK_StudentCoreServices_Service'), ('FK_StudentPrimaryEmphasis_ClinicalEmphasis'),
    ('FK_StudentPrimaryEmphasis_PrimaryEmphasis'), ('FK_studentSchedule_Rotation'),
    ('FK_studentSchedule_Week'), ('FK_visitor_endWeek'), ('FK_visitor_StartWeek'),
    ('FK_weekGradYear_Week')
) AS k (ForeignKeyName)
    ON k.ForeignKeyName = fk.name
WHERE fk.is_not_trusted = 1
    OR fk.is_disabled = 1
ORDER BY t.name, fk.name;

-- @apply
ALTER TABLE ClinicalScheduler.dbo.Didactic WITH CHECK CHECK CONSTRAINT FK_Didactic_Week;
ALTER TABLE ClinicalScheduler.dbo.Didactic WITH CHECK CHECK CONSTRAINT FK_Didactic_Week1;
ALTER TABLE ClinicalScheduler.dbo.externalEmailSent WITH CHECK CHECK CONSTRAINT FK_externalEmailSent_Week;
ALTER TABLE ClinicalScheduler.dbo.InstructorSchedule WITH CHECK CHECK CONSTRAINT FK_InstructorSchedule_Rotation;
ALTER TABLE ClinicalScheduler.dbo.InstructorSchedule WITH CHECK CHECK CONSTRAINT FK_InstructorSchedule_Week;
ALTER TABLE ClinicalScheduler.dbo.link_Service_CoreService WITH CHECK CHECK CONSTRAINT FK_link_Service_CoreService_Service;
ALTER TABLE ClinicalScheduler.dbo.ManualPreScheduleItem WITH CHECK CHECK CONSTRAINT FK_ManualPreScheduleItem_Rotation;
ALTER TABLE ClinicalScheduler.dbo.ManualPreScheduleItem WITH CHECK CHECK CONSTRAINT FK_ManualPreScheduleItem_Week;
ALTER TABLE ClinicalScheduler.dbo.RequestSequence WITH CHECK CHECK CONSTRAINT FK_RequestSequence_Service;
ALTER TABLE ClinicalScheduler.dbo.Rotation WITH CHECK CHECK CONSTRAINT FK_Rotation_Service;
ALTER TABLE ClinicalScheduler.dbo.RotationWeeklyPref WITH CHECK CHECK CONSTRAINT FK_RotationWeeklyPref_Rotation;
ALTER TABLE ClinicalScheduler.dbo.RotationWeeklyPref WITH CHECK CHECK CONSTRAINT FK_RotationWeeklyPref_Week;
ALTER TABLE ClinicalScheduler.dbo.ScheduleAudit WITH CHECK CHECK CONSTRAINT FK_ScheduleAudit_Rotation;
ALTER TABLE ClinicalScheduler.dbo.ScheduleAudit WITH CHECK CHECK CONSTRAINT FK_ScheduleAudit_Week;
ALTER TABLE ClinicalScheduler.dbo.ServiceRequest WITH CHECK CHECK CONSTRAINT FK_ServiceRequest_Service;
ALTER TABLE ClinicalScheduler.dbo.ServiceRequestDetail WITH CHECK CHECK CONSTRAINT FK_ServiceRequestDetail_Rotation;
ALTER TABLE ClinicalScheduler.dbo.ServiceRequestDetail WITH CHECK CHECK CONSTRAINT FK_ServiceRequestDetail_ServiceRequest;
ALTER TABLE ClinicalScheduler.dbo.ServiceRequestDetail WITH CHECK CHECK CONSTRAINT FK_ServiceRequestDetail_Week;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem WITH CHECK CHECK CONSTRAINT FK_SNAP_ManualPreScheduleItem_Rotation;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ManualPreScheduleItem WITH CHECK CHECK CONSTRAINT FK_SNAP_ManualPreScheduleItem_Week;
ALTER TABLE ClinicalScheduler.dbo.SNAP_RotationWeeklyPref WITH CHECK CHECK CONSTRAINT FK_SNAP_RotationWeeklyPref_Rotation;
ALTER TABLE ClinicalScheduler.dbo.SNAP_RotationWeeklyPref WITH CHECK CHECK CONSTRAINT FK_SNAP_RotationWeeklyPref_Week;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequest WITH CHECK CHECK CONSTRAINT FK_SNAP_ServiceRequest_Service;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequestDetail WITH CHECK CHECK CONSTRAINT FK_SNAP_ServiceRequestDetail_Rotation;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequestDetail WITH CHECK CHECK CONSTRAINT FK_SNAP_ServiceRequestDetail_ServiceRequest;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequestDetail WITH CHECK CHECK CONSTRAINT FK_SNAP_ServiceRequestDetail_Week;
ALTER TABLE ClinicalScheduler.dbo.StreamEmphasis WITH CHECK CHECK CONSTRAINT FK_StreamEmphasis_Week;
ALTER TABLE ClinicalScheduler.dbo.StreamEmphasis WITH CHECK CHECK CONSTRAINT FK_StreamEmphasis_Week1;
ALTER TABLE ClinicalScheduler.dbo.StudentCoreServices WITH CHECK CHECK CONSTRAINT FK_StudentCoreServices_CoreService;
ALTER TABLE ClinicalScheduler.dbo.StudentCoreServices WITH CHECK CHECK CONSTRAINT FK_StudentCoreServices_Service;
ALTER TABLE ClinicalScheduler.dbo.StudentPrimaryEmphasis WITH CHECK CHECK CONSTRAINT FK_StudentPrimaryEmphasis_ClinicalEmphasis;
ALTER TABLE ClinicalScheduler.dbo.StudentPrimaryEmphasis WITH CHECK CHECK CONSTRAINT FK_StudentPrimaryEmphasis_PrimaryEmphasis;
ALTER TABLE ClinicalScheduler.dbo.studentSchedule WITH CHECK CHECK CONSTRAINT FK_studentSchedule_Rotation;
ALTER TABLE ClinicalScheduler.dbo.studentSchedule WITH CHECK CHECK CONSTRAINT FK_studentSchedule_Week;
ALTER TABLE ClinicalScheduler.dbo.visitor WITH CHECK CHECK CONSTRAINT FK_visitor_endWeek;
ALTER TABLE ClinicalScheduler.dbo.visitor WITH CHECK CHECK CONSTRAINT FK_visitor_StartWeek;
ALTER TABLE ClinicalScheduler.dbo.weekGradYear WITH CHECK CHECK CONSTRAINT FK_weekGradYear_Week;

-- @verify
-- KeysFound should be 37 and KeysStillUntrusted 0.
SELECT
    COUNT(fk.object_id) AS KeysFound,
    SUM(CASE WHEN fk.is_not_trusted = 1 OR fk.is_disabled = 1 THEN 1 ELSE 0 END) AS KeysStillUntrusted
FROM ClinicalScheduler.sys.foreign_keys AS fk
WHERE fk.name IN (
    'FK_Didactic_Week', 'FK_Didactic_Week1', 'FK_externalEmailSent_Week',
    'FK_InstructorSchedule_Rotation', 'FK_InstructorSchedule_Week',
    'FK_link_Service_CoreService_Service', 'FK_ManualPreScheduleItem_Rotation',
    'FK_ManualPreScheduleItem_Week', 'FK_RequestSequence_Service', 'FK_Rotation_Service',
    'FK_RotationWeeklyPref_Rotation', 'FK_RotationWeeklyPref_Week', 'FK_ScheduleAudit_Rotation',
    'FK_ScheduleAudit_Week', 'FK_ServiceRequest_Service', 'FK_ServiceRequestDetail_Rotation',
    'FK_ServiceRequestDetail_ServiceRequest', 'FK_ServiceRequestDetail_Week',
    'FK_SNAP_ManualPreScheduleItem_Rotation', 'FK_SNAP_ManualPreScheduleItem_Week',
    'FK_SNAP_RotationWeeklyPref_Rotation', 'FK_SNAP_RotationWeeklyPref_Week',
    'FK_SNAP_ServiceRequest_Service', 'FK_SNAP_ServiceRequestDetail_Rotation',
    'FK_SNAP_ServiceRequestDetail_ServiceRequest', 'FK_SNAP_ServiceRequestDetail_Week',
    'FK_StreamEmphasis_Week', 'FK_StreamEmphasis_Week1', 'FK_StudentCoreServices_CoreService',
    'FK_StudentCoreServices_Service', 'FK_StudentPrimaryEmphasis_ClinicalEmphasis',
    'FK_StudentPrimaryEmphasis_PrimaryEmphasis', 'FK_studentSchedule_Rotation',
    'FK_studentSchedule_Week', 'FK_visitor_endWeek', 'FK_visitor_StartWeek',
    'FK_weekGradYear_Week'
);
