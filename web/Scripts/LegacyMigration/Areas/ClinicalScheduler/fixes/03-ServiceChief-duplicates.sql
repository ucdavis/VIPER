/*
ServiceChief: delete chiefs recorded twice for one service.

For each (MothraID, serviceID) with more than one row, the lowest id is kept and the others are
deleted. On Production this is the pair 58 and 73, so 73 is deleted. Nothing stores
ServiceChief.id: CF uses it only to delete a chief, and permissions in CF and VIPER 2 (CTS, through
cts.vwServiceChiefs) match by MothraID and service. A second run finds nothing to delete. CF's add
doesn't check for an existing row, so the fix should run again before the final migration.

Run with: RunFix.bat ClinicalScheduler <Environment> 03-ServiceChief-duplicates [apply]

CF pages to check, before and after:
  - CfPage in the preview: the service page, where the chief is listed once instead of twice.
  - As the chief (Impersonate in the left nav): Reports > "Edit Rotation Schedule for Clinicians"
    still lists the service's rotations.
  - VIPER 2 CTS pages that depend on service chief access, for that person.
*/

-- @safeText: ServiceName, MothraID, FixAction, CfPage

-- @preview
-- One line per row in a duplicate group, with what the fix does to it.
WITH dupGroups AS (
    SELECT
        sc.MothraID,
        sc.serviceID,
        MIN(sc.id) AS KeepId
    FROM ClinicalScheduler.dbo.ServiceChief AS sc
    GROUP BY sc.MothraID, sc.serviceID
    HAVING COUNT(*) > 1
)
SELECT
    sc.serviceID,
    s.ServiceName,
    sc.MothraID,
    sc.id,
    CASE WHEN sc.id = g.KeepId THEN 'Keep' ELSE 'Delete' END AS FixAction,
    '/clinicalscheduler/manage/default.cfm?page=service&serviceID=' + CAST(sc.serviceID AS varchar(10)) AS CfPage
FROM dupGroups AS g
INNER JOIN ClinicalScheduler.dbo.ServiceChief AS sc
    ON sc.MothraID = g.MothraID
    AND sc.serviceID = g.serviceID
LEFT JOIN ClinicalScheduler.dbo.Service AS s
    ON s.Service_ID = sc.serviceID
ORDER BY sc.serviceID, sc.MothraID, sc.id;

-- @apply
-- MothraID uses ClinicalScheduler's collation, since a table variable otherwise takes the
-- collation of the database the connection starts in.
DECLARE @Groups TABLE (
    MothraID varchar(8) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
    serviceID int NOT NULL,
    KeepId int NOT NULL PRIMARY KEY
);

-- Duplicate groups found, with the id to keep.
-- UPDLOCK and HOLDLOCK block other writes to the table until the transaction ends.
INSERT INTO @Groups (MothraID, serviceID, KeepId)
SELECT
    sc.MothraID,
    sc.serviceID,
    MIN(sc.id)
FROM ClinicalScheduler.dbo.ServiceChief AS sc WITH (UPDLOCK, HOLDLOCK)
GROUP BY sc.MothraID, sc.serviceID
HAVING COUNT(*) > 1;

DELETE sc
OUTPUT
    deleted.id,
    deleted.MothraID,
    deleted.serviceID
FROM ClinicalScheduler.dbo.ServiceChief AS sc
INNER JOIN @Groups AS g
    ON g.MothraID = sc.MothraID
    AND g.serviceID = sc.serviceID
WHERE sc.id > g.KeepId;

-- @verify
-- Groups left: should be 0 unless CF added a chief twice since.
SELECT COUNT(*) AS GroupsLeft
FROM (
    SELECT sc.MothraID
    FROM ClinicalScheduler.dbo.ServiceChief AS sc
    GROUP BY sc.MothraID, sc.serviceID
    HAVING COUNT(*) > 1
) AS g;

-- One line per chief row (the table is small). RowsForChief should be 1 throughout, and the services in
-- the preview should still list their chief, under the preview's "Keep" id.
SELECT
    sc.serviceID,
    s.ServiceName,
    sc.MothraID,
    sc.id,
    COUNT(*) OVER (PARTITION BY sc.MothraID, sc.serviceID) AS RowsForChief
FROM ClinicalScheduler.dbo.ServiceChief AS sc
LEFT JOIN ClinicalScheduler.dbo.Service AS s
    ON s.Service_ID = sc.serviceID
ORDER BY sc.serviceID, sc.MothraID, sc.id;
