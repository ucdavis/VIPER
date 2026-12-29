/*
Service, genericFormValue: change the text columns to varchar(max), since SQL Server has deprecated
the text type.

  - Service.Description and Service.Equipment stay nullable.
  - genericFormValue.formValue stays NOT NULL.

genericFormValueBk.formValue, in a backup table that exists only on Production, is also text. The
fix leaves it out, since the table may be dropped.

CF reads and writes these columns with parameters that work for both types. The Brain's mapping of
the two Service columns is commented out, but the Brain reads the rest of the Service table. The fix
locks that table, so it shouldn't run while the Brain runs.

The fix names the columns' current collation, SQL_Latin1_General_CP1_CI_AS, since ALTER COLUMN
otherwise applies the database default. The preview shows the current one.

The preview and verify sections return the same two results. The first shows each column's type, and
the second its row count, non-NULL count and total bytes. Compare the second before and after: the
numbers should match unless someone saved a service or an on-call form in between.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying. A
second run changes nothing. The dry run locks both tables until it rolls back, and CF pages that use
them wait for that time.

Run with: RunFix.bat ClinicalScheduler <Environment> 17-text-to-varchar-max [apply]

CF pages to check, after:
  - Services in the left nav: open a service, change Description and Equipment, and save. Both
    should show the new text, with line breaks and quotes intact.
  - As a student (Impersonate in the left nav): the service list on the student selection form,
    where the information icon shows a service's description and equipment.
  - Reports, Surgery On Call Report: the saved assignments should show, and a change should still be
    there after saving and reopening the page.
*/

-- @safeText: TableName, ColumnName, TypeName, CollationName

-- @preview
-- Current type, nullability and collation of each column.
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS TypeName,
    c.max_length AS MaxLengthBytes,
    c.is_nullable AS IsNullable,
    c.collation_name AS CollationName
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
INNER JOIN ClinicalScheduler.sys.types AS ty
    ON ty.user_type_id = c.user_type_id
WHERE (t.name = 'Service' AND c.name IN ('Description', 'Equipment'))
    OR (t.name = 'genericFormValue' AND c.name = 'formValue')
ORDER BY t.name, c.column_id;

-- Rows, non-NULL values and total bytes per column, to compare with the verify section.
WITH lengths AS (
    SELECT 'Service' AS TableName, 'Description' AS ColumnName, CAST(DATALENGTH(s.Description) AS bigint) AS Bytes
    FROM ClinicalScheduler.dbo.Service AS s
    UNION ALL
    SELECT 'Service', 'Equipment', CAST(DATALENGTH(s.Equipment) AS bigint)
    FROM ClinicalScheduler.dbo.Service AS s
    UNION ALL
    SELECT 'genericFormValue', 'formValue', CAST(DATALENGTH(gfv.formValue) AS bigint)
    FROM ClinicalScheduler.dbo.genericFormValue AS gfv
)
SELECT
    l.TableName,
    l.ColumnName,
    COUNT(*) AS TotalRows,
    COUNT(l.Bytes) AS NonNullRows,
    SUM(l.Bytes) AS TotalBytes
FROM lengths AS l
GROUP BY l.TableName, l.ColumnName
ORDER BY l.TableName, l.ColumnName;

-- @apply
ALTER TABLE ClinicalScheduler.dbo.Service
    ALTER COLUMN Description varchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
ALTER TABLE ClinicalScheduler.dbo.Service
    ALTER COLUMN Equipment varchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;
ALTER TABLE ClinicalScheduler.dbo.genericFormValue
    ALTER COLUMN formValue varchar(max) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;

-- @verify
-- Every column should be varchar with MaxLengthBytes -1 (max). IsNullable should be 1 on the Service
-- columns and 0 on formValue.
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    ty.name AS TypeName,
    c.max_length AS MaxLengthBytes,
    c.is_nullable AS IsNullable,
    c.collation_name AS CollationName
FROM ClinicalScheduler.sys.columns AS c
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = c.object_id
INNER JOIN ClinicalScheduler.sys.types AS ty
    ON ty.user_type_id = c.user_type_id
WHERE (t.name = 'Service' AND c.name IN ('Description', 'Equipment'))
    OR (t.name = 'genericFormValue' AND c.name = 'formValue')
ORDER BY t.name, c.column_id;

-- Rows, non-NULL values and total bytes per column. These should match the preview.
WITH lengths AS (
    SELECT 'Service' AS TableName, 'Description' AS ColumnName, CAST(DATALENGTH(s.Description) AS bigint) AS Bytes
    FROM ClinicalScheduler.dbo.Service AS s
    UNION ALL
    SELECT 'Service', 'Equipment', CAST(DATALENGTH(s.Equipment) AS bigint)
    FROM ClinicalScheduler.dbo.Service AS s
    UNION ALL
    SELECT 'genericFormValue', 'formValue', CAST(DATALENGTH(gfv.formValue) AS bigint)
    FROM ClinicalScheduler.dbo.genericFormValue AS gfv
)
SELECT
    l.TableName,
    l.ColumnName,
    COUNT(*) AS TotalRows,
    COUNT(l.Bytes) AS NonNullRows,
    SUM(l.Bytes) AS TotalBytes
FROM lengths AS l
GROUP BY l.TableName, l.ColumnName
ORDER BY l.TableName, l.ColumnName;
