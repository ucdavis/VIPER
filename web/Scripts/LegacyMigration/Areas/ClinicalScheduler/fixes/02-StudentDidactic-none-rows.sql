/*
StudentDidactic: delete the rows with Didactic_ID 0.

CF's preferences save writes one of these for each question a student answers "none". No Didactic
row has ID 0, and every CF read of StudentDidactic inner-joins Didactic (CFC/Didactic.cfc), so no
CF page sees these rows. The Brain and VIPER 2 don't read the table. CF keeps writing them, so the
fix should run again before the final migration; a second run deletes only rows CF has written
since. The fix stops without changes if a Didactic row with ID 0 exists, since CF would then read
these rows.

Run with: RunFix.bat ClinicalScheduler <Environment> 02-StudentDidactic-none-rows [apply]

CF pages to check for the preview's sample students, before and after (Impersonate in the left nav
shows the student's own pages):
  - Student Selection: the elective/didactic preferences page (studentSelection page=extraDidactic),
    Clinical Emphasis, and Validation show the same choices.
  - Reports > "Validate All Student Requests" and "Student Week Count by Service" for the grad year
    show the same results for them.
*/

-- @safeText: Mothra_ID, Didactic_Name, Didactic_Type, FixAction

-- @preview
-- Must be 0, or the fix stops without changes.
SELECT COUNT(*) AS DidacticRowsWithId0
FROM ClinicalScheduler.dbo.Didactic AS d
WHERE d.Didactic_ID = 0;

-- One line per grad year, with its rows to delete and students.
SELECT
    sd.GradYear,
    COUNT(*) AS RowsToDelete,
    COUNT(DISTINCT sd.Mothra_ID) AS Students
FROM ClinicalScheduler.dbo.StudentDidactic AS sd
WHERE sd.Didactic_ID = 0
GROUP BY sd.GradYear
ORDER BY sd.GradYear DESC;

-- Five sample students from the latest grad year, one line per choice.
WITH latest AS (
    SELECT MAX(sd.GradYear) AS GradYear
    FROM ClinicalScheduler.dbo.StudentDidactic AS sd
    WHERE sd.Didactic_ID = 0
),
samples AS (
    SELECT DISTINCT TOP (5) sd.Mothra_ID, sd.GradYear
    FROM ClinicalScheduler.dbo.StudentDidactic AS sd
    INNER JOIN latest AS l
        ON l.GradYear = sd.GradYear
    WHERE sd.Didactic_ID = 0
    ORDER BY sd.Mothra_ID
)
SELECT
    RTRIM(s.Mothra_ID) AS Mothra_ID,
    sd.GradYear,
    sd.StudentDidactic_ID,
    sd.Didactic_ID,
    d.Didactic_Name,
    d.Didactic_Type,
    CASE WHEN sd.Didactic_ID = 0 THEN 'Delete' ELSE 'Keep' END AS FixAction
FROM samples AS s
INNER JOIN ClinicalScheduler.dbo.StudentDidactic AS sd
    ON sd.Mothra_ID = s.Mothra_ID
    AND sd.GradYear = s.GradYear
LEFT JOIN ClinicalScheduler.dbo.Didactic AS d
    ON d.Didactic_ID = sd.Didactic_ID
ORDER BY s.Mothra_ID, sd.StudentDidactic_ID;

-- @apply
IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.dbo.Didactic AS d
    WHERE d.Didactic_ID = 0
)
    THROW 50002, 'A Didactic row with ID 0 exists, so CF reads these rows. Nothing was changed.', 1;

DELETE sd
OUTPUT
    deleted.StudentDidactic_ID,
    deleted.Mothra_ID,
    deleted.GradYear,
    deleted.Didactic_ID
FROM ClinicalScheduler.dbo.StudentDidactic AS sd
WHERE sd.Didactic_ID = 0;

-- @verify
-- Should be 0 unless a student saved preferences since. Nothing in the database marks which
-- students had these rows, so the preview's sample students are checked in CF.
SELECT COUNT(*) AS RowsLeft
FROM ClinicalScheduler.dbo.StudentDidactic AS sd
WHERE sd.Didactic_ID = 0;
