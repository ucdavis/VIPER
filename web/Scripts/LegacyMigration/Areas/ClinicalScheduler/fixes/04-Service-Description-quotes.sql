/*
Service.Description: restore Word smart quotes and dashes damaged into control characters.

The damage kept only the low byte of each Unicode quote or dash, so each control character is
replaced by the character it came from, in the column's Windows-1252 code page: 0x18 (U+2018) left
single quote, 0x19 (U+2019) right single quote or apostrophe, 0x1C (U+201C) left double quote,
0x1D (U+201D) right double quote, 0x13 (U+2013) en dash, 0x14 (U+2014) em dash. On Production the
damage is 0x19, 0x1C and 0x1D on services 19 and 29. The fix follows the rule rather than those
IDs, and a second run finds nothing to change. LastMod and ModBy stay as they are.

Description is a text column, so it is cast to varchar(max), which can be written back. The
comparisons use a binary collation, since control characters may not compare reliably under the
database's collation.

The preview's positions list is the undo record: each damaged character's service, position and
original code, with no description text. Putting a character back means setting that position to
CHAR(OriginalCode).

The Brain loads Description with each Service but never reads or writes it.

Run with: RunFix.bat ClinicalScheduler <Environment> 04-Service-Description-quotes [apply]

CF pages to check, before and after: CfPage in the preview, the service page, where the quotes
should show instead of boxes or gaps.
*/

-- @safeText: ServiceName, CfPage

-- @preview
DECLARE @DamagePattern varchar(20) =
    '%[' + CHAR(19) + CHAR(20) + CHAR(24) + CHAR(25) + CHAR(28) + CHAR(29) + ']%';

-- One line per affected service.
SELECT
    s.Service_ID,
    s.ServiceName,
    '/clinicalscheduler/manage/default.cfm?page=service&serviceID=' + CAST(s.Service_ID AS varchar(10)) AS CfPage
FROM ClinicalScheduler.dbo.Service AS s
WHERE CAST(s.Description AS varchar(max)) COLLATE Latin1_General_BIN LIKE @DamagePattern
ORDER BY s.Service_ID;

-- One line per damaged character, with its position in the description and its code.
WITH damaged AS (
    SELECT
        s.Service_ID,
        CAST(s.Description AS varchar(max)) COLLATE Latin1_General_BIN AS Txt
    FROM ClinicalScheduler.dbo.Service AS s
    WHERE CAST(s.Description AS varchar(max)) COLLATE Latin1_General_BIN LIKE @DamagePattern
),
positions AS (
    SELECT
        d.Service_ID,
        PATINDEX(@DamagePattern, d.Txt) AS Position,
        d.Txt
    FROM damaged AS d
    UNION ALL
    SELECT
        p.Service_ID,
        p.Position + PATINDEX(@DamagePattern, SUBSTRING(p.Txt, p.Position + 1, DATALENGTH(p.Txt))),
        p.Txt
    FROM positions AS p
    WHERE PATINDEX(@DamagePattern, SUBSTRING(p.Txt, p.Position + 1, DATALENGTH(p.Txt))) > 0
)
SELECT
    p.Service_ID,
    p.Position,
    ASCII(SUBSTRING(p.Txt, p.Position, 1)) AS OriginalCode
FROM positions AS p
ORDER BY p.Service_ID, p.Position
OPTION (MAXRECURSION 0);

-- The same damage in Equipment, for information only; this fix doesn't change it.
SELECT COUNT(*) AS EquipmentRowsDamaged
FROM ClinicalScheduler.dbo.Service AS s
WHERE CAST(s.Equipment AS varchar(max)) COLLATE Latin1_General_BIN LIKE @DamagePattern;

-- @apply
DECLARE @Pattern varchar(20) =
    '%[' + CHAR(19) + CHAR(20) + CHAR(24) + CHAR(25) + CHAR(28) + CHAR(29) + ']%';

UPDATE s
SET s.Description = f.Fixed
OUTPUT
    inserted.Service_ID
FROM ClinicalScheduler.dbo.Service AS s
CROSS APPLY (
    SELECT CAST(s.Description AS varchar(max)) COLLATE Latin1_General_BIN AS Original
) AS t
CROSS APPLY (
    SELECT REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(t.Original,
        CHAR(24), CHAR(145)),
        CHAR(25), CHAR(146)),
        CHAR(28), CHAR(147)),
        CHAR(29), CHAR(148)),
        CHAR(19), CHAR(150)),
        CHAR(20), CHAR(151)) AS Fixed
) AS f
WHERE t.Original LIKE @Pattern;

-- @verify
DECLARE @CheckPattern varchar(20) =
    '%[' + CHAR(19) + CHAR(20) + CHAR(24) + CHAR(25) + CHAR(28) + CHAR(29) + ']%';

-- Should be 0.
SELECT COUNT(*) AS ServicesStillDamaged
FROM ClinicalScheduler.dbo.Service AS s
WHERE CAST(s.Description AS varchar(max)) COLLATE Latin1_General_BIN LIKE @CheckPattern;
