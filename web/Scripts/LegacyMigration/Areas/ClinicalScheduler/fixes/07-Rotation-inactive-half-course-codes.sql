/*
Rotation: clear the course code on inactive rotations that have only half of one.

Every rotation should have both SubjCode and CrseNumb, or neither, which a CHECK constraint can then
enforce. For inactive rotations with only one of the two, the fix clears it, leaving neither; the
missing half isn't recorded anywhere to fill it in from. Active rotations are left to be corrected
by hand, and the preview counts any that still have half a code. A blank value counts as missing.
A second run finds nothing to change.

The Brain reads Rotation and maps both columns, but doesn't use them.

Run with: RunFix.bat ClinicalScheduler <Environment> 07-Rotation-inactive-half-course-codes [apply]

CF pages to check, before and after: CfPage in the preview, the rotation's page, where the course
code shows empty after the fix.
*/

-- @safeText: Rot_Name, Rot_Abbrev, SubjCode, CrseNumb, FixAction, CfPage

-- @preview
-- One line per inactive rotation with half a course code, with how often students were scheduled on it.
SELECT
    r.Rot_ID,
    r.Rot_Name,
    r.Rot_Abbrev,
    r.SubjCode,
    r.CrseNumb,
    sched.ScheduleRows,
    sched.LastWeekStart,
    'Clear' AS FixAction,
    '/clinicalscheduler/manage/default.cfm?page=rotation&rotationID=' + CAST(r.Rot_ID AS varchar(10)) AS CfPage
FROM ClinicalScheduler.dbo.Rotation AS r
CROSS APPLY (
    SELECT
        COUNT(ss.studentSchedule_ID) AS ScheduleRows,
        MAX(w.DateStart) AS LastWeekStart
    FROM ClinicalScheduler.dbo.studentSchedule AS ss
    LEFT JOIN ClinicalScheduler.dbo.Week AS w
        ON w.Week_ID = ss.Week_ID
    WHERE ss.Rot_ID = r.Rot_ID
) AS sched
WHERE r.active = 0
    AND (
        (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NOT NULL)
        OR (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NOT NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NULL)
    )
ORDER BY r.Rot_ID;

-- Active rotations with half a course code, for information only; this fix doesn't change them.
SELECT COUNT(*) AS ActiveRotationsWithHalfCode
FROM ClinicalScheduler.dbo.Rotation AS r
WHERE r.active = 1
    AND (
        (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NOT NULL)
        OR (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NOT NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NULL)
    );

-- @apply
UPDATE r
SET
    r.SubjCode = NULL,
    r.CrseNumb = NULL
OUTPUT
    deleted.Rot_ID,
    deleted.SubjCode,
    deleted.CrseNumb
FROM ClinicalScheduler.dbo.Rotation AS r
WHERE r.active = 0
    AND (
        (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NOT NULL)
        OR (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NOT NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NULL)
    );

-- @verify
-- Should be 0.
SELECT COUNT(*) AS InactiveRotationsWithHalfCodeLeft
FROM ClinicalScheduler.dbo.Rotation AS r
WHERE r.active = 0
    AND (
        (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NOT NULL)
        OR (NULLIF(LTRIM(RTRIM(r.SubjCode)), '') IS NOT NULL AND NULLIF(LTRIM(RTRIM(r.CrseNumb)), '') IS NULL)
    );
