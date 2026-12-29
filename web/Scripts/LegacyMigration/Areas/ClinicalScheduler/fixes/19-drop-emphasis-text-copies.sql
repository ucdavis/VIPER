/*
StudentPrimaryEmphasis, link_PrimEmphasis_ClinEmphasis: drop the text copies of the primary emphasis
abbreviation.

  - StudentPrimaryEmphasis.PRIMARYEmpasisAbbrev repeats the emphasis in primaryEmphasisID.
  - link_PrimEmphasis_ClinEmphasis.PrimaryEmphasis repeats the emphasis in PrimaryEmphasis_ID.

Both ID columns have a foreign key to PrimaryEmphasis, whose Emphasis_Abbrev holds the same value.
CF reads the abbreviation from there and doesn't read or write either copy. The Brain doesn't use
these tables. Two Outcomes procedures, usp_oa_get_NAVLEUCDClinicalEmphasis and
usp_oa_get_NAVLEUCDClinicalEmphasisPassingRate, name PRIMARYEmpasisAbbrev only inside comments.

The fix stops with nothing changed if any copy differs from the abbreviation of the emphasis its ID
names, since that value would be lost. The preview counts those rows, and both counts should be 0.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying. A
second run fails in the preview with "Invalid column name", which means the fix has already been
applied. The dry run locks both tables until it rolls back, and CF pages that use them wait for that
time.

Run with: RunFix.bat ClinicalScheduler <Environment> 19-drop-emphasis-text-copies [apply]

CF pages to check, after:
  - As a student (Impersonate in the left nav): the Didactic and Clinical Emphasis steps of the
    student selection form. Both should save, and Clinical Emphasis should list its options.
  - Reports, Emphasis (Didactic / Clinical): each student's emphases should show.
*/

-- @safeText: TableName, ColumnName

-- @preview
-- Filled is the number of rows with a copy. Mismatched should be 0 in both tables.
WITH copies AS (
    SELECT
        'StudentPrimaryEmphasis' AS TableName,
        'PRIMARYEmpasisAbbrev' AS ColumnName,
        NULLIF(LTRIM(RTRIM(spe.PRIMARYEmpasisAbbrev)), '') AS CopiedAbbrev,
        LTRIM(RTRIM(pe.Emphasis_Abbrev)) AS Abbrev
    FROM ClinicalScheduler.dbo.StudentPrimaryEmphasis AS spe
    LEFT JOIN ClinicalScheduler.dbo.PrimaryEmphasis AS pe
        ON pe.Primary_ID = spe.primaryEmphasisID
    UNION ALL
    SELECT
        'link_PrimEmphasis_ClinEmphasis',
        'PrimaryEmphasis',
        NULLIF(LTRIM(RTRIM(l.PrimaryEmphasis)), ''),
        LTRIM(RTRIM(pe.Emphasis_Abbrev))
    FROM ClinicalScheduler.dbo.link_PrimEmphasis_ClinEmphasis AS l
    LEFT JOIN ClinicalScheduler.dbo.PrimaryEmphasis AS pe
        ON pe.Primary_ID = l.PrimaryEmphasis_ID
)
SELECT
    c.TableName,
    c.ColumnName,
    COUNT(*) AS TotalRows,
    COUNT(c.CopiedAbbrev) AS Filled,
    SUM(CASE WHEN c.CopiedAbbrev IS NOT NULL AND (c.Abbrev IS NULL OR c.Abbrev <> c.CopiedAbbrev) THEN 1 ELSE 0 END) AS Mismatched
FROM copies AS c
GROUP BY c.TableName, c.ColumnName
ORDER BY c.TableName;

-- @apply
IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.dbo.StudentPrimaryEmphasis AS spe
    LEFT JOIN ClinicalScheduler.dbo.PrimaryEmphasis AS pe
        ON pe.Primary_ID = spe.primaryEmphasisID
    WHERE NULLIF(LTRIM(RTRIM(spe.PRIMARYEmpasisAbbrev)), '') IS NOT NULL
        AND (pe.Emphasis_Abbrev IS NULL OR LTRIM(RTRIM(pe.Emphasis_Abbrev)) <> LTRIM(RTRIM(spe.PRIMARYEmpasisAbbrev)))
)
    THROW 50019, 'A PRIMARYEmpasisAbbrev value differs from its emphasis ID. Nothing was changed.', 1;

IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.dbo.link_PrimEmphasis_ClinEmphasis AS l
    LEFT JOIN ClinicalScheduler.dbo.PrimaryEmphasis AS pe
        ON pe.Primary_ID = l.PrimaryEmphasis_ID
    WHERE NULLIF(LTRIM(RTRIM(l.PrimaryEmphasis)), '') IS NOT NULL
        AND (pe.Emphasis_Abbrev IS NULL OR LTRIM(RTRIM(pe.Emphasis_Abbrev)) <> LTRIM(RTRIM(l.PrimaryEmphasis)))
)
    THROW 50019, 'A link table PrimaryEmphasis value differs from its emphasis ID. Nothing was changed.', 1;

ALTER TABLE ClinicalScheduler.dbo.StudentPrimaryEmphasis DROP COLUMN PRIMARYEmpasisAbbrev;
ALTER TABLE ClinicalScheduler.dbo.link_PrimEmphasis_ClinEmphasis DROP COLUMN PrimaryEmphasis;

-- @verify
-- Should be 0.
SELECT COUNT(*) AS TextCopiesLeft
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
WHERE (t.name = 'StudentPrimaryEmphasis' AND c.name = 'PRIMARYEmpasisAbbrev')
    OR (t.name = 'link_PrimEmphasis_ClinEmphasis' AND c.name = 'PrimaryEmphasis');
