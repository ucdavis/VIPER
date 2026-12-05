/*
visitor: delete stays entered twice.

Rows with the same mothraid, gradYear, startWeekID and endWeekID record one stay, so the lowest id
is kept and the others are deleted. Separate stays in one grad year have different weeks and are
kept. On Production this is one pair. CF reads visitor by mothraid and grad year, and uses id only
as the row key on the visiting-students page, so nothing stores it. The Brain doesn't use the
table. A second run finds nothing to delete.

Run with: RunFix.bat ClinicalScheduler <Environment> 06-visitor-duplicate-stays [apply]

CF pages to check, before and after: CfPage in the preview, the visiting-students page for the
grad year, where the visitor is listed once instead of twice, and the visitor's schedule, which
should look the same.
*/

-- @safeText: mothraid, addUser, modifyUser, FixAction, CfPage

-- @preview
-- One line per row in a duplicate stay, with what the fix does to it.
WITH dupStays AS (
    SELECT
        v.mothraid,
        v.gradYear,
        v.startWeekID,
        v.endWeekID,
        MIN(v.id) AS KeepId
    FROM ClinicalScheduler.dbo.visitor AS v
    GROUP BY v.mothraid, v.gradYear, v.startWeekID, v.endWeekID
    HAVING COUNT(*) > 1
)
SELECT
    v.id,
    v.mothraid,
    v.gradYear,
    v.startWeekID,
    v.endWeekID,
    v.addUser,
    v.addDate,
    v.modifyUser,
    v.modifyDate,
    CASE WHEN v.id = d.KeepId THEN 'Keep' ELSE 'Delete' END AS FixAction,
    '/clinicalscheduler/manage/default.cfm?page=visitingStudents' AS CfPage
FROM dupStays AS d
INNER JOIN ClinicalScheduler.dbo.visitor AS v
    ON v.mothraid = d.mothraid
    AND v.gradYear = d.gradYear
    AND v.startWeekID = d.startWeekID
    AND v.endWeekID = d.endWeekID
ORDER BY v.gradYear, v.mothraid, v.id;

-- @apply
-- mothraid uses ClinicalScheduler's collation, since a table variable otherwise takes the
-- collation of the database the connection starts in.
DECLARE @Stays TABLE (
    mothraid varchar(8) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    gradYear int NOT NULL,
    startWeekID int NOT NULL,
    endWeekID int NOT NULL,
    KeepId int NOT NULL PRIMARY KEY
);

-- Duplicate stays found, with the id to keep.
-- UPDLOCK and HOLDLOCK block other writes to the table until the transaction ends.
INSERT INTO @Stays (mothraid, gradYear, startWeekID, endWeekID, KeepId)
SELECT
    v.mothraid,
    v.gradYear,
    v.startWeekID,
    v.endWeekID,
    MIN(v.id)
FROM ClinicalScheduler.dbo.visitor AS v WITH (UPDLOCK, HOLDLOCK)
GROUP BY v.mothraid, v.gradYear, v.startWeekID, v.endWeekID
HAVING COUNT(*) > 1;

DELETE v
OUTPUT
    deleted.id,
    deleted.mothraid,
    deleted.gradYear,
    deleted.startWeekID,
    deleted.endWeekID,
    deleted.addUser,
    deleted.addDate,
    deleted.modifyUser,
    deleted.modifyDate
FROM ClinicalScheduler.dbo.visitor AS v
INNER JOIN @Stays AS s
    ON s.mothraid = v.mothraid
    AND s.gradYear = v.gradYear
    AND s.startWeekID = v.startWeekID
    AND s.endWeekID = v.endWeekID
WHERE v.id > s.KeepId;

-- @verify
-- Should be 0 unless CF added a stay twice since.
SELECT COUNT(*) AS DuplicateStaysLeft
FROM (
    SELECT v.mothraid
    FROM ClinicalScheduler.dbo.visitor AS v
    GROUP BY v.mothraid, v.gradYear, v.startWeekID, v.endWeekID
    HAVING COUNT(*) > 1
) AS d;
