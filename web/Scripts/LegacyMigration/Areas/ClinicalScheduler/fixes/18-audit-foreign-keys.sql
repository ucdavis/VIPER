/*
AdminAudit, externalRequestAudit: add foreign keys to the rotation and the external request that
each audit row records.

  - AdminAudit.rot_ID to Rotation.
  - externalRequestAudit.externalRequestId to externalRequest.

ScheduleAudit.externalStudentId gets no key, since CF's external students page can delete a student
whose audit rows should keep the ID. A key would either block that delete or, with ON DELETE SET
NULL, clear the ID.

No CF page deletes a Rotation or externalRequest row. CF writes AdminAudit only when a rotation's
grade mode changes. It saves an external request before writing the request's audit row. Both
columns are nullable, and the keys allow NULL, which CF writes to externalRequestId for audit rows
about a practice or an approver notification.

The preview counts the rows that each key would reject. Both counts should be 0, and any other count
makes the apply fail with nothing committed. ALTER TABLE reports no row count, so the runner always
asks for confirmation before applying. A second run skips any key that already exists.

The dry run locks AdminAudit, Rotation, externalRequestAudit and externalRequest until it rolls back,
and CF pages that use them wait for that time. The Brain reads Rotation, so the fix shouldn't run
while the Brain runs.

Run with: RunFix.bat ClinicalScheduler <Environment> 18-audit-foreign-keys [apply]

CF pages to check, after:
  - Rotations in the left nav: open a rotation's grade mode page, change the rotation grade mode, and
    save. Reports, View admin audit trail should show the change.
  - As a student (Impersonate in the left nav): External Rotation Requests, where creating a request
    and then editing it should both save. Reports, View external request audit trail should show both.
*/

-- @safeText: TableName, ColumnName, ReferencedTableName, ForeignKeyName

-- @preview
-- Rows each new key would reject. Both counts should be 0.
SELECT 'AdminAudit' AS TableName, 'rot_ID' AS ColumnName, 'Rotation' AS ReferencedTableName, COUNT(*) AS OrphanRows
FROM ClinicalScheduler.dbo.AdminAudit AS c
LEFT JOIN ClinicalScheduler.dbo.Rotation AS p ON p.Rot_ID = c.rot_ID
WHERE c.rot_ID IS NOT NULL AND p.Rot_ID IS NULL
UNION ALL
SELECT 'externalRequestAudit', 'externalRequestId', 'externalRequest', COUNT(*)
FROM ClinicalScheduler.dbo.externalRequestAudit AS c
LEFT JOIN ClinicalScheduler.dbo.externalRequest AS p ON p.externalRequestId = c.externalRequestId
WHERE c.externalRequestId IS NOT NULL AND p.externalRequestId IS NULL;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.FK_AdminAudit_Rotation') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.AdminAudit WITH CHECK ADD CONSTRAINT FK_AdminAudit_Rotation
        FOREIGN KEY (rot_ID) REFERENCES ClinicalScheduler.dbo.Rotation (Rot_ID);
IF OBJECT_ID('ClinicalScheduler.dbo.FK_externalRequestAudit_externalRequest') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.externalRequestAudit WITH CHECK ADD CONSTRAINT FK_externalRequestAudit_externalRequest
        FOREIGN KEY (externalRequestId) REFERENCES ClinicalScheduler.dbo.externalRequest (externalRequestId);

-- @verify
-- One line per key: 2 lines, both with IsNotTrusted 0 and IsDisabled 0.
SELECT
    t.name AS TableName,
    fk.name AS ForeignKeyName,
    rt.name AS ReferencedTableName,
    fk.is_not_trusted AS IsNotTrusted,
    fk.is_disabled AS IsDisabled
FROM ClinicalScheduler.sys.foreign_keys AS fk
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = fk.parent_object_id
INNER JOIN ClinicalScheduler.sys.tables AS rt
    ON rt.object_id = fk.referenced_object_id
WHERE fk.name IN ('FK_AdminAudit_Rotation', 'FK_externalRequestAudit_externalRequest')
ORDER BY t.name;
