/*
Service.Externship: change the int flag to bit, NOT NULL, with a default of 0.

DO NOT APPLY ON PRODUCTION UNTIL THE BRAIN'S YEARLY RUN IS FINISHED. The run is expected in late
December 2026 or early January 2027. The Brain maps this column as an Integer and loads it with every
service, although no Brain code uses the value. Loading a bit into that mapping hasn't been tested,
and an error there could stop the run. The script doesn't check whether the run is finished.

CF writes 0 or 1 from a checkbox and tests the column for 1, as it does with the table's bit flags.
CF's createService leaves the column out of its insert, so the default keeps that insert working.
NULL, which CF treats as 0, becomes 0.

A bit stores any nonzero number as 1. The fix stops with nothing changed if the column holds a value
other than 0, 1 or NULL.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying. A
second run finds the column already bit and NOT NULL, with its default, and changes nothing. The dry
run locks Service until it rolls back, and CF pages that use services wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 20-Service-Externship-bit [apply]

To check, after:
  - CF, Services in the left nav: open a service, change the Externship checkbox, save, and change
    it back. Adding a new service should also work.
  - CF, as a student (Impersonate in the left nav): the elective service selection page should open,
    and externship services should behave as before.
  - The Brain should load services without an error before its next Production run.
*/

-- @safeText: TypeName, DefaultName

-- @preview
-- Current type of the column.
SELECT
    ty.name AS TypeName,
    c.is_nullable AS IsNullable,
    dc.name AS DefaultName
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
INNER JOIN ClinicalScheduler.sys.types AS ty
    ON ty.user_type_id = c.user_type_id
LEFT JOIN ClinicalScheduler.sys.default_constraints AS dc
    ON dc.object_id = c.default_object_id
WHERE t.name = 'Service' AND c.name = 'Externship';

-- Rows per value. Only 0, 1 and NULL should appear. NULL becomes 0.
SELECT s.Externship, COUNT(*) AS ServiceRows
FROM ClinicalScheduler.dbo.Service AS s
GROUP BY s.Externship
ORDER BY s.Externship;

-- @apply
IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.dbo.Service AS s
    WHERE s.Externship NOT IN (0, 1)
)
    THROW 50020, 'Service.Externship holds a value other than 0, 1 or NULL. Nothing was changed.', 1;

UPDATE s
SET s.Externship = 0
OUTPUT
    deleted.Service_ID,
    deleted.Externship
FROM ClinicalScheduler.dbo.Service AS s
WHERE s.Externship IS NULL;

IF EXISTS (
    SELECT 1
    FROM ClinicalScheduler.sys.columns AS c
    INNER JOIN ClinicalScheduler.sys.types AS ty
        ON ty.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID('ClinicalScheduler.dbo.Service')
        AND c.name = 'Externship'
        AND (ty.name <> 'bit' OR c.is_nullable = 1)
)
    ALTER TABLE ClinicalScheduler.dbo.Service ALTER COLUMN Externship bit NOT NULL;

IF OBJECT_ID('ClinicalScheduler.dbo.DF_Service_Externship') IS NULL
    ALTER TABLE ClinicalScheduler.dbo.Service
        ADD CONSTRAINT DF_Service_Externship DEFAULT ((0)) FOR Externship;

-- @verify
-- Should be bit, with IsNullable 0 and DefaultName DF_Service_Externship.
SELECT
    ty.name AS TypeName,
    c.is_nullable AS IsNullable,
    dc.name AS DefaultName
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
INNER JOIN ClinicalScheduler.sys.types AS ty
    ON ty.user_type_id = c.user_type_id
LEFT JOIN ClinicalScheduler.sys.default_constraints AS dc
    ON dc.object_id = c.default_object_id
WHERE t.name = 'Service' AND c.name = 'Externship';

-- Rows per value. The count for 1 should match the preview, and the count for 0 should match its 0
-- and NULL counts together, unless someone saved a service in between.
SELECT s.Externship, COUNT(*) AS ServiceRows
FROM ClinicalScheduler.dbo.Service AS s
GROUP BY s.Externship
ORDER BY s.Externship;
