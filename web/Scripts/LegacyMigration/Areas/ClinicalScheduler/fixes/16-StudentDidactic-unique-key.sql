/*
StudentDidactic: add a unique constraint on its natural key, one row per student, grad year and
didactic.

Run this fix only after these are in place:
  - CF's change to setStudentDidactic (CFC/Didactic.cfc), which writes no row for "none". Without
    it, a student who ticks no elective block and picks no secondary emphasis gets two rows with
    Didactic_ID 0, and the constraint would turn that save into an error page.
  - Fix 02, run again after that CF change is deployed, to delete the Didactic_ID 0 rows CF wrote
    in the meantime.
  - Fix 08, which changes Mothra_ID to varchar(8) and fails if this constraint already exists.

setStudentDidactic is the table's only writer. It deletes the student's rows for the grad year and
then inserts one row per choice, and the page offers each didactic once. The delete and the inserts
aren't in one transaction, so two saves for the same student at the same moment can still try to
insert the same row. The second then gets an error page.

The preview counts duplicate groups the way the constraint compares them (case-insensitive,
trailing spaces ignored). Any count above 0 makes the apply fail, and then nothing is committed. A
second run finds the constraint and changes nothing. The dry run locks the table until it rolls
back, and CF pages that use it wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 16-StudentDidactic-unique-key [apply]

CF pages to check, after:
  - As a student (Impersonate in the left nav): the elective/didactic preferences page
    (studentSelection page=extraDidactic), saved once with no block ticked and no secondary
    emphasis, and once with a choice for each. Both saves should succeed, and the page should show
    the saved choices.
*/

-- @safeText: TableName, ConstraintName, ColumnName, TypeName

-- @preview
-- All three should be 0. NoneRows are the rows fix 02 deletes, and NoneDuplicateGroups are the
-- duplicates among them.
WITH grouped AS (
    SELECT
        sd.Didactic_ID,
        COUNT(*) AS RowsInGroup
    FROM ClinicalScheduler.dbo.StudentDidactic AS sd
    GROUP BY sd.Mothra_ID, sd.GradYear, sd.Didactic_ID
)
SELECT
    COALESCE(SUM(CASE WHEN g.Didactic_ID = 0 THEN g.RowsInGroup ELSE 0 END), 0) AS NoneRows,
    COALESCE(SUM(CASE WHEN g.Didactic_ID = 0 AND g.RowsInGroup > 1 THEN 1 ELSE 0 END), 0) AS NoneDuplicateGroups,
    COALESCE(SUM(CASE WHEN g.Didactic_ID <> 0 AND g.RowsInGroup > 1 THEN 1 ELSE 0 END), 0) AS OtherDuplicateGroups
FROM grouped AS g;

-- The key columns. After fix 08, Mothra_ID is varchar with MaxLengthBytes 8, and IsNullable is 0 on
-- all three.
SELECT
    c.name AS ColumnName,
    ty.name AS TypeName,
    c.max_length AS MaxLengthBytes,
    c.is_nullable AS IsNullable
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
INNER JOIN ClinicalScheduler.sys.types AS ty
    ON ty.user_type_id = c.user_type_id
WHERE t.name = 'StudentDidactic'
    AND c.name IN ('Mothra_ID', 'GradYear', 'Didactic_ID')
ORDER BY c.column_id;

-- @apply
IF OBJECT_ID('ClinicalScheduler.dbo.UQ_StudentDidactic_MothraID_GradYear_DidacticID') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.StudentDidactic
        ADD CONSTRAINT UQ_StudentDidactic_MothraID_GradYear_DidacticID UNIQUE (Mothra_ID, GradYear, Didactic_ID);

-- @verify
-- One line per key column of the constraint, in key order: 3 lines.
SELECT
    t.name AS TableName,
    kc.name AS ConstraintName,
    ic.key_ordinal AS KeyOrder,
    c.name AS ColumnName
FROM ClinicalScheduler.sys.key_constraints AS kc
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = kc.parent_object_id
INNER JOIN ClinicalScheduler.sys.index_columns AS ic
    ON ic.object_id = kc.parent_object_id
    AND ic.index_id = kc.unique_index_id
INNER JOIN ClinicalScheduler.sys.columns AS c
    ON c.object_id = ic.object_id
    AND c.column_id = ic.column_id
WHERE kc.name = 'UQ_StudentDidactic_MothraID_GradYear_DidacticID'
ORDER BY ic.key_ordinal;
