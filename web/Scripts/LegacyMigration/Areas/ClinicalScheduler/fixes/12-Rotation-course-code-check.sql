/*
Rotation: add a CHECK constraint that SubjCode and CrseNumb are both set or both empty.

A blank or space-only value counts as empty, matching fix 07, and so does the empty SubjCode that
CF's rotation save writes when the field is left blank. Run fix 07 first in the same environment.
Until then, the inactive rotations it corrects break the constraint, and the dry run fails. The
preview counts the rotations that still have half a course code. Any active rotation it lists
needs correcting by hand first.

Run this fix only after CF's rotation form check (manage/processForms.cfc, rotation) is deployed.
The check shows a message when only one of the two codes is filled in. Without it, the constraint
turns that save into an error page.

A second run finds the constraint and changes nothing.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying.

Run with: RunFix.bat ClinicalScheduler <Environment> 12-Rotation-course-code-check [apply]

CF pages to check, after: a rotation's page, saved once with both codes and once with neither.
Both saves should succeed.
*/

-- @safeText: Rot_Name, Rot_Abbrev, SubjCode, CrseNumb, CfPage, ConstraintName

-- @preview
-- Rotations with half a course code, by whether they're active. Both counts should be 0.
SELECT
    COUNT(CASE WHEN r.active = 1 THEN 1 END) AS ActiveWithHalfCode,
    COUNT(CASE WHEN r.active = 0 THEN 1 END) AS InactiveWithHalfCode
FROM ClinicalScheduler.dbo.Rotation AS r
WHERE (LTRIM(ISNULL(r.SubjCode, '')) = '' AND LTRIM(ISNULL(r.CrseNumb, '')) <> '')
    OR (LTRIM(ISNULL(r.SubjCode, '')) <> '' AND LTRIM(ISNULL(r.CrseNumb, '')) = '');

-- Active rotations with half a course code, to correct by hand before applying.
SELECT
    r.Rot_ID,
    r.Rot_Name,
    r.Rot_Abbrev,
    r.SubjCode,
    r.CrseNumb,
    '/clinicalscheduler/manage/default.cfm?page=rotation&rotationID=' + CAST(r.Rot_ID AS varchar(10)) AS CfPage
FROM ClinicalScheduler.dbo.Rotation AS r
WHERE r.active = 1
    AND (
        (LTRIM(ISNULL(r.SubjCode, '')) = '' AND LTRIM(ISNULL(r.CrseNumb, '')) <> '')
        OR (LTRIM(ISNULL(r.SubjCode, '')) <> '' AND LTRIM(ISNULL(r.CrseNumb, '')) = '')
    )
ORDER BY r.Rot_ID;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.CK_Rotation_SubjCodeCrseNumb') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Rotation WITH CHECK
        ADD CONSTRAINT CK_Rotation_SubjCodeCrseNumb CHECK (
            (LTRIM(ISNULL(SubjCode, '')) = '' AND LTRIM(ISNULL(CrseNumb, '')) = '')
            OR (LTRIM(ISNULL(SubjCode, '')) <> '' AND LTRIM(ISNULL(CrseNumb, '')) <> '')
        );

-- @verify
-- Should be one line, with IsNotTrusted 0 and IsDisabled 0.
SELECT
    cc.name AS ConstraintName,
    cc.is_not_trusted AS IsNotTrusted,
    cc.is_disabled AS IsDisabled
FROM ClinicalScheduler.sys.check_constraints AS cc
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = cc.parent_object_id
WHERE t.name = 'Rotation'
    AND cc.name = 'CK_Rotation_SubjCodeCrseNumb';
