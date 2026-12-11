/*
studentSchedule.potentialScheduleID 0, and the audit rows written with area and action swapped.

A one-off batch in 2023 wrote 0 to studentSchedule.potentialScheduleID on 438 rows, where every
other row not tied to a Brain schedule has NULL, and wrote their ScheduleAudit rows with area
"Added to rotation" and action "Students" swapped. The fix sets the 0s to NULL and swaps area and
action back. It swaps every audit row with area "Added to rotation" and action "Students", whether
or not the batch wrote it, since "Added to rotation" is an action, not an area. Audit rows with area
"Added to rotation" and any other action aren't changed. CF gives potentialScheduleID 0 no meaning,
and the Brain doesn't map the column. A second run finds nothing to change.

The Brain reads studentSchedule, though not this column.

Run with: RunFix.bat ClinicalScheduler <Environment> 05-potentialScheduleID-zero-batch [apply]

CF pages to check, before and after: the audit trail (Reports > "View schedule audit trail", or the
"Audit Trail" link on a sample student's schedule, which filters to area Students) for the sample
row's grad year. The row's entry is missing from the Students filter before the fix and shows area
Students and action "Added to rotation" after it. The sample student's schedule should look the same.
*/

-- @safeText: Mothra_ID, mothraID, area, action, modBy

-- @preview
-- One line per studentSchedule row with potentialScheduleID 0.
SELECT
    ss.studentSchedule_ID,
    ss.Mothra_ID,
    ss.Rot_ID,
    ss.Week_ID,
    ss.potentialScheduleID
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.potentialScheduleID = 0
ORDER BY ss.studentSchedule_ID;

-- One line per audit row with area and action swapped.
SELECT
    sa.ScheduleAudit_ID,
    sa.mothraID,
    sa.rot_ID,
    sa.week_ID,
    sa.area,
    sa.action,
    sa.modBy,
    sa.timestamp
FROM ClinicalScheduler.dbo.ScheduleAudit AS sa
WHERE sa.area = 'Added to rotation'
    AND sa.action = 'Students'
ORDER BY sa.ScheduleAudit_ID;

-- @apply
UPDATE ss
SET ss.potentialScheduleID = NULL
OUTPUT
    inserted.studentSchedule_ID
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.potentialScheduleID = 0;

UPDATE sa
SET
    sa.area = 'Students',
    sa.action = 'Added to rotation'
OUTPUT
    inserted.ScheduleAudit_ID
FROM ClinicalScheduler.dbo.ScheduleAudit AS sa
WHERE sa.area = 'Added to rotation'
    AND sa.action = 'Students';

-- @verify
-- Should be 0.
SELECT COUNT(*) AS ZeroRowsLeft
FROM ClinicalScheduler.dbo.studentSchedule AS ss
WHERE ss.potentialScheduleID = 0;

-- Should be 0.
SELECT COUNT(*) AS SwappedAuditRowsLeft
FROM ClinicalScheduler.dbo.ScheduleAudit AS sa
WHERE sa.area = 'Added to rotation'
    AND sa.action = 'Students';
