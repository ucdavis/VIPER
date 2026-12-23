/*
Didactic.ForcesClinicalEmphasis_ID: add a foreign key to ClinicalEmphasis.

The column holds the clinical emphasis that a didactic option requires its students to take. It is
nullable, and the key allows NULL, which CF writes when no emphasis is chosen. CF sets the column
from a list of the ClinicalEmphasis rows, or copies it from the previous year at the rollover. No CF
page deletes a ClinicalEmphasis row. The Brain doesn't use either table.

The preview counts the rows that the key would reject. The count should be 0, and any other count
makes the apply fail with nothing committed. ALTER TABLE reports no row count, so the runner always
asks for confirmation before applying. A second run finds the key and changes nothing. The dry run
locks both tables until it rolls back, and CF pages that use them wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 21-Didactic-clinical-emphasis-foreign-key [apply]

CF page to check, after: the grad year settings page
(/clinicalscheduler/manage/default.cfm?page=yearSettings). Saving a didactic option should work both
with an emphasis chosen under Forces Clinical and with that list left blank.
*/

-- @safeText: TableName, ForeignKeyName, ReferencedTableName

-- @preview
-- OrphanRows should be 0.
SELECT
    COUNT(*) AS TotalRows,
    COUNT(d.ForcesClinicalEmphasis_ID) AS FilledRows,
    SUM(CASE WHEN d.ForcesClinicalEmphasis_ID IS NOT NULL AND ce.ClinicalEmphasis_ID IS NULL THEN 1 ELSE 0 END) AS OrphanRows
FROM ClinicalScheduler.dbo.Didactic AS d
LEFT JOIN ClinicalScheduler.dbo.ClinicalEmphasis AS ce
    ON ce.ClinicalEmphasis_ID = d.ForcesClinicalEmphasis_ID;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.FK_Didactic_ClinicalEmphasis') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Didactic WITH CHECK ADD CONSTRAINT FK_Didactic_ClinicalEmphasis
        FOREIGN KEY (ForcesClinicalEmphasis_ID) REFERENCES ClinicalScheduler.dbo.ClinicalEmphasis (ClinicalEmphasis_ID);

-- @verify
-- Should be one line, with IsNotTrusted 0 and IsDisabled 0.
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
WHERE fk.name = 'FK_Didactic_ClinicalEmphasis';
