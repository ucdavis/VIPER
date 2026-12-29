/*
StudentDidactic, ServiceRequest, SNAP_ServiceRequest: change Mothra_ID to varchar(8), the type the
other ClinicalScheduler tables use, and make the StudentDidactic columns NOT NULL.

  - StudentDidactic.Mothra_ID: nchar(10), nullable, to varchar(8) NOT NULL.
  - StudentDidactic.GradYear and Didactic_ID: nullable to NOT NULL.
  - ServiceRequest.Mothra_ID and SNAP_ServiceRequest.Mothra_ID: varchar(9) to varchar(8).

Run it before fixes 09, 15 and 16. Fixes 09 and 16 add unique keys that include Mothra_ID, and
fix 15 adds a foreign key on StudentDidactic.GradYear.

The fix trims trailing spaces from the three Mothra_ID columns before the change. nchar pads every
StudentDidactic value to 10 characters, so the fix first changes that column to varchar(10), which
keeps the padding, and then trims it. Comparisons in SQL Server ignore trailing spaces, so CF's reads
and joins on these columns return the same rows afterward. CF's only StudentDidactic writer
(CFC/Didactic.cfc, setStudentDidactic) always supplies all three columns. The Brain maps
ServiceRequest.Mothra_ID with length 9, but its Hibernate configuration doesn't check the schema.

The preview counts, per column, the values longer than 8 characters after trimming, the values
with a leading space, the values with a character other than a letter, a digit or a space, and the
NULLs. A value longer than 8 characters makes the apply fail with nothing committed, and so does a
NULL in a StudentDidactic column. Check any value with a leading space or another character before
applying, since the fix keeps it as it is, and converting StudentDidactic's nchar to varchar turns
a character outside the database's code page into "?". The fix names the columns' current
collation, SQL_Latin1_General_CP1_CI_AS, since ALTER COLUMN otherwise applies the database
default, and the preview shows the current one.

SQL Server doesn't change the type or nullability of a column that an index uses. The fix drops
IX_StudentDidactic_student, IX_StudentDidactic_gradYear and IX_ServiceRequest_MothraID and creates
them again with the same columns and default storage options. The preview shows each index's
current fill factor and compression. If either isn't the default (0 and NONE), change the CREATE
INDEX to match before applying. A statistic made by CREATE STATISTICS on one of the columns also
blocks the change, and the preview lists those with UserCreated 1.

ALTER TABLE reports no row count, so the runner always asks for confirmation before applying. The
apply's three row counts are, in order, the trims of StudentDidactic, ServiceRequest and
SNAP_ServiceRequest. Its two result files list the ServiceRequest and SNAP_ServiceRequest rows
trimmed, with their old length. Before fixes 09, 15 and 16 are applied, a second run changes no
rows and only rebuilds the three indexes. After fix 16, a second run fails with nothing committed,
since the unique key on StudentDidactic.Mothra_ID blocks the change back to varchar(8). The dry run
locks the three tables until it rolls back, and CF pages that use them wait for that time. The
Brain reads SNAP_ServiceRequest during a run, so the fix shouldn't run while the Brain runs.

Run with: RunFix.bat ClinicalScheduler <Environment> 08-MothraId-varchar8 [apply]

CF pages to check, after:
  - As a student (Impersonate in the left nav): the student selection form (studentSelection),
    saved with a changed didactic choice and a changed request. Both should save and show the
    new choices.
*/

-- @safeText: TableName, ColumnName, TypeName, CollationName, IndexName, CompressionDesc, StatName

-- @preview
-- Values that block or need a look before the change, per column. TooLong and NullRows should be 0.
WITH vals AS (
    SELECT 'StudentDidactic' AS TableName, 'Mothra_ID' AS ColumnName, CAST(sd.Mothra_ID AS nvarchar(10)) AS Val
    FROM ClinicalScheduler.dbo.StudentDidactic AS sd
    UNION ALL
    SELECT 'ServiceRequest', 'Mothra_ID', CAST(sr.Mothra_ID AS nvarchar(10))
    FROM ClinicalScheduler.dbo.ServiceRequest AS sr
    UNION ALL
    SELECT 'SNAP_ServiceRequest', 'Mothra_ID', CAST(ssr.Mothra_ID AS nvarchar(10))
    FROM ClinicalScheduler.dbo.SNAP_ServiceRequest AS ssr
),
flags AS (
    SELECT
        v.TableName,
        v.ColumnName,
        CASE WHEN LEN(v.Val) > 8 THEN 1 ELSE 0 END AS IsTooLong,
        CASE WHEN v.Val LIKE N' %' THEN 1 ELSE 0 END AS HasLeadingSpace,
        CASE WHEN PATINDEX(N'%[^0-9A-Za-z ]%', v.Val COLLATE Latin1_General_BIN2) > 0 THEN 1 ELSE 0 END AS HasOtherCharacter,
        CASE WHEN v.Val IS NULL THEN 1 ELSE 0 END AS IsNullValue
    FROM vals AS v
)
SELECT
    f.TableName,
    f.ColumnName,
    COUNT(*) AS TotalRows,
    SUM(f.IsTooLong) AS TooLong,
    SUM(f.HasLeadingSpace) AS LeadingSpace,
    SUM(f.HasOtherCharacter) AS OtherCharacter,
    SUM(f.IsNullValue) AS NullRows
FROM flags AS f
GROUP BY f.TableName, f.ColumnName
ORDER BY f.TableName;

-- NULLs in StudentDidactic.GradYear and Didactic_ID. Both should be 0.
SELECT
    SUM(CASE WHEN sd.GradYear IS NULL THEN 1 ELSE 0 END) AS NullGradYear,
    SUM(CASE WHEN sd.Didactic_ID IS NULL THEN 1 ELSE 0 END) AS NullDidacticId
FROM ClinicalScheduler.dbo.StudentDidactic AS sd;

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
WHERE (t.name = 'StudentDidactic' AND c.name IN ('Mothra_ID', 'GradYear', 'Didactic_ID'))
    OR (t.name IN ('ServiceRequest', 'SNAP_ServiceRequest') AND c.name = 'Mothra_ID')
ORDER BY t.name, c.column_id;

-- Storage options of the three indexes, which the fix drops and creates again.
SELECT
    i.name AS IndexName,
    i.fill_factor AS IndexFillFactor,
    i.is_padded AS IsPadded,
    p.data_compression_desc AS CompressionDesc
FROM ClinicalScheduler.sys.indexes AS i
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = i.object_id
INNER JOIN ClinicalScheduler.sys.partitions AS p
    ON p.object_id = i.object_id
    AND p.index_id = i.index_id
WHERE (t.name = 'StudentDidactic' AND i.name IN ('IX_StudentDidactic_student', 'IX_StudentDidactic_gradYear'))
    OR (t.name = 'ServiceRequest' AND i.name = 'IX_ServiceRequest_MothraID');

-- Statistics on the columns. One made by CREATE STATISTICS (UserCreated 1) blocks ALTER COLUMN.
SELECT
    t.name AS TableName,
    c.name AS ColumnName,
    st.name AS StatName,
    st.user_created AS UserCreated
FROM ClinicalScheduler.sys.stats AS st
INNER JOIN ClinicalScheduler.sys.stats_columns AS sc
    ON sc.object_id = st.object_id
    AND sc.stats_id = st.stats_id
INNER JOIN ClinicalScheduler.sys.columns AS c
    ON c.object_id = sc.object_id
    AND c.column_id = sc.column_id
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = st.object_id
WHERE (t.name = 'StudentDidactic' AND c.name IN ('Mothra_ID', 'GradYear', 'Didactic_ID'))
    OR (t.name IN ('ServiceRequest', 'SNAP_ServiceRequest') AND c.name = 'Mothra_ID')
ORDER BY t.name, c.name, st.name;

-- @apply
DROP INDEX IX_StudentDidactic_student ON ClinicalScheduler.dbo.StudentDidactic;
DROP INDEX IX_StudentDidactic_gradYear ON ClinicalScheduler.dbo.StudentDidactic;
DROP INDEX IX_ServiceRequest_MothraID ON ClinicalScheduler.dbo.ServiceRequest;

ALTER TABLE ClinicalScheduler.dbo.StudentDidactic
    ALTER COLUMN Mothra_ID varchar(10) COLLATE SQL_Latin1_General_CP1_CI_AS NULL;

UPDATE sd
SET sd.Mothra_ID = RTRIM(sd.Mothra_ID)
FROM ClinicalScheduler.dbo.StudentDidactic AS sd
WHERE DATALENGTH(sd.Mothra_ID) > DATALENGTH(RTRIM(sd.Mothra_ID));

UPDATE sr
SET sr.Mothra_ID = RTRIM(sr.Mothra_ID)
OUTPUT inserted.Request_ID, DATALENGTH(deleted.Mothra_ID) AS OldLength
FROM ClinicalScheduler.dbo.ServiceRequest AS sr
WHERE DATALENGTH(sr.Mothra_ID) > DATALENGTH(RTRIM(sr.Mothra_ID));

UPDATE ssr
SET ssr.Mothra_ID = RTRIM(ssr.Mothra_ID)
OUTPUT inserted.Request_ID, DATALENGTH(deleted.Mothra_ID) AS OldLength
FROM ClinicalScheduler.dbo.SNAP_ServiceRequest AS ssr
WHERE DATALENGTH(ssr.Mothra_ID) > DATALENGTH(RTRIM(ssr.Mothra_ID));

ALTER TABLE ClinicalScheduler.dbo.StudentDidactic
    ALTER COLUMN Mothra_ID varchar(8) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;
ALTER TABLE ClinicalScheduler.dbo.StudentDidactic ALTER COLUMN GradYear int NOT NULL;
ALTER TABLE ClinicalScheduler.dbo.StudentDidactic ALTER COLUMN Didactic_ID int NOT NULL;
ALTER TABLE ClinicalScheduler.dbo.ServiceRequest
    ALTER COLUMN Mothra_ID varchar(8) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;
ALTER TABLE ClinicalScheduler.dbo.SNAP_ServiceRequest
    ALTER COLUMN Mothra_ID varchar(8) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL;

CREATE NONCLUSTERED INDEX IX_StudentDidactic_student ON ClinicalScheduler.dbo.StudentDidactic (Mothra_ID ASC);
CREATE NONCLUSTERED INDEX IX_StudentDidactic_gradYear ON ClinicalScheduler.dbo.StudentDidactic (GradYear ASC);
CREATE NONCLUSTERED INDEX IX_ServiceRequest_MothraID ON ClinicalScheduler.dbo.ServiceRequest (Mothra_ID ASC);

-- @verify
-- Every Mothra_ID should be varchar, MaxLengthBytes 8, and every column IsNullable 0.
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
WHERE (t.name = 'StudentDidactic' AND c.name IN ('Mothra_ID', 'GradYear', 'Didactic_ID'))
    OR (t.name IN ('ServiceRequest', 'SNAP_ServiceRequest') AND c.name = 'Mothra_ID')
ORDER BY t.name, c.column_id;

-- The three indexes: should be 3.
SELECT COUNT(*) AS IndexesFound
FROM ClinicalScheduler.sys.indexes AS i
INNER JOIN ClinicalScheduler.sys.tables AS t
    ON t.object_id = i.object_id
WHERE (t.name = 'StudentDidactic' AND i.name IN ('IX_StudentDidactic_student', 'IX_StudentDidactic_gradYear'))
    OR (t.name = 'ServiceRequest' AND i.name = 'IX_ServiceRequest_MothraID');
