using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Practice.APIs.Migrations
{
    /// <inheritdoc />
    public partial class BackfillLotNumbersToNewFormat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

--------------------------------------------------------------------------------
-- 1. Resolve the code Prefix and effective date for every existing MaterialLot.
--
--    Prefix = the lot's Material.MaterialClassId directly (e.g. 'NVL', 'TP', 'BB').
--    This is always present and unambiguous - it does NOT require resolving which
--    specific Warehouse (e.g. NVL01 vs NVL02) the lot physically sits in, because the
--    lot code only ever shows the class prefix, never a specific warehouse id, and
--    MaterialLots itself has no WarehouseId column to place it in one anyway.
--
--    Effective date = the earliest matching InventoryReceipt's ReceiptDate (datetime,
--    used both for the yyMMdd code and as the chronological tiebreaker within a group),
--    or, for lots with no receipt at all, the migration's run date (CAST(SYSDATETIME() AS date)).
--------------------------------------------------------------------------------

IF OBJECT_ID('tempdb..#LotResolved') IS NOT NULL DROP TABLE #LotResolved;
IF OBJECT_ID('tempdb..#LotMapping') IS NOT NULL DROP TABLE #LotMapping;

;WITH ReceiptResolvedCte AS (
    SELECT ml.LotNumber,
           ml.MaterialId,
           m.MaterialClassId AS Prefix,
           receipt.ReceiptDate AS ReceiptDate
    FROM MaterialLots ml
    JOIN Materials m ON m.MaterialId = ml.MaterialId
    OUTER APPLY (
        SELECT TOP 1 ir.ReceiptDate
        FROM InventoryReceiptEntries ire
        JOIN InventoryReceipts ir ON ir.InventoryReceiptId = ire.InventoryReceiptId
        WHERE ire.LotNumber = ml.LotNumber
        ORDER BY ir.ReceiptDate ASC
    ) receipt
)
SELECT LotNumber, MaterialId, Prefix, ReceiptDate,
       CASE WHEN ReceiptDate IS NULL THEN 1 ELSE 0 END AS IsFallback,
       CAST(COALESCE(ReceiptDate, SYSDATETIME()) AS date) AS EffectiveDate
INTO #LotResolved
FROM ReceiptResolvedCte;

IF EXISTS (SELECT 1 FROM #LotResolved WHERE Prefix IS NULL OR Prefix = '')
BEGIN
    RAISERROR('LotNumber backfill aborted: one or more lots have no Material.MaterialClassId to derive a code prefix from.', 16, 1);
    ROLLBACK TRANSACTION;
    RETURN;
END

IF (SELECT COUNT(*) FROM #LotResolved) <> (SELECT COUNT(*) FROM MaterialLots)
BEGIN
    RAISERROR('LotNumber backfill aborted: resolved lot count does not match MaterialLots row count; some lot could not be joined to its Material.', 16, 1);
    ROLLBACK TRANSACTION;
    RETURN;
END

--------------------------------------------------------------------------------
-- 2. Assign the new code: {Prefix}{yyMMdd}-{seq:D2}, sequence per (Prefix, EffectiveDate)
--    group - shared across every warehouse that maps to the same Prefix - ordered by the
--    real receipt chronology (ReceiptDate) first, falling back to the numeric suffix of the
--    OLD LotNumber for lots with no receipt (stable order within the fallback/today bucket).
--------------------------------------------------------------------------------

;WITH OrderedCte AS (
    SELECT *,
           ROW_NUMBER() OVER (
               PARTITION BY Prefix, EffectiveDate
               ORDER BY
                   CASE WHEN IsFallback = 0 THEN 0 ELSE 1 END ASC,
                   ReceiptDate ASC,
                   TRY_CAST(SUBSTRING(LotNumber, PATINDEX('%[0-9]%', LotNumber + '0'), 8000) AS int) ASC,
                   LotNumber ASC
           ) AS Seq
    FROM #LotResolved
)
SELECT LotNumber AS OldLotNumber,
       MaterialId,
       Prefix,
       EffectiveDate,
       IsFallback,
       Seq,
       Prefix + FORMAT(EffectiveDate, 'yyMMdd') + '-' + RIGHT('0' + CAST(Seq AS varchar(3)), 2) AS NewLotNumber
INTO #LotMapping
FROM OrderedCte;

IF EXISTS (SELECT 1 FROM #LotMapping WHERE Seq > 99)
BEGIN
    RAISERROR('LotNumber backfill aborted: a (Prefix, Date) group exceeds 99 lots; widen the sequence format (e.g. D3) before proceeding.', 16, 1);
    ROLLBACK TRANSACTION;
    RETURN;
END

IF EXISTS (SELECT NewLotNumber FROM #LotMapping GROUP BY NewLotNumber HAVING COUNT(*) > 1)
BEGIN
    RAISERROR('LotNumber backfill aborted: generated duplicate new lot numbers; investigate before proceeding.', 16, 1);
    ROLLBACK TRANSACTION;
    RETURN;
END

--------------------------------------------------------------------------------
-- 3. Cascade the rename. MaterialLots.LotNumber is the PK; MaterialSubLots.LotNumber,
--    InventoryLogs.LotNumber, StockTakes.LotNumber and IssueLots.MaterialLotId are the
--    real FK columns pointing at it (verified against the EF model/migrations - note
--    InventoryReceiptEntries.LotNumber is NOT FK-constrained). InventoryReceiptEntries.LotNumber
--    and StockLocationHistories.LotNumber are denormalized (non-FK) copies, updated too for
--    consistency.
--------------------------------------------------------------------------------

ALTER TABLE MaterialSubLots NOCHECK CONSTRAINT ALL;
ALTER TABLE InventoryLogs NOCHECK CONSTRAINT ALL;
ALTER TABLE StockTakes NOCHECK CONSTRAINT ALL;
ALTER TABLE IssueLots NOCHECK CONSTRAINT ALL;

UPDATE ml SET ml.LotNumber = map.NewLotNumber
FROM MaterialLots ml
JOIN #LotMapping map ON map.OldLotNumber = ml.LotNumber;

UPDATE t SET t.LotNumber = map.NewLotNumber
FROM MaterialSubLots t
JOIN #LotMapping map ON map.OldLotNumber = t.LotNumber;

UPDATE t SET t.LotNumber = map.NewLotNumber
FROM InventoryLogs t
JOIN #LotMapping map ON map.OldLotNumber = t.LotNumber;

UPDATE t SET t.LotNumber = map.NewLotNumber
FROM StockTakes t
JOIN #LotMapping map ON map.OldLotNumber = t.LotNumber;

UPDATE t SET t.MaterialLotId = map.NewLotNumber
FROM IssueLots t
JOIN #LotMapping map ON map.OldLotNumber = t.MaterialLotId;

UPDATE t SET t.LotNumber = map.NewLotNumber
FROM InventoryReceiptEntries t
JOIN #LotMapping map ON map.OldLotNumber = t.LotNumber;

UPDATE t SET t.LotNumber = map.NewLotNumber
FROM StockLocationHistories t
JOIN #LotMapping map ON map.OldLotNumber = t.LotNumber;

-- Re-enable and force SQL Server to revalidate every FK it just bypassed.
ALTER TABLE MaterialSubLots WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE InventoryLogs WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE StockTakes WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE IssueLots WITH CHECK CHECK CONSTRAINT ALL;

--------------------------------------------------------------------------------
-- 4. Seed LotCounters so a real lot created today continues the sequence correctly.
--    Only fallback groups (EffectiveDate = migration run date) matter here - a lot created
--    in the future will never target a past historical EffectiveDate.
--------------------------------------------------------------------------------

INSERT INTO LotCounters (Prefix, CounterDate, LastSequence)
SELECT Prefix, EffectiveDate, MAX(Seq)
FROM #LotMapping
WHERE IsFallback = 1
GROUP BY Prefix, EffectiveDate;

DROP TABLE #LotResolved;
DROP TABLE #LotMapping;

COMMIT TRANSACTION;
");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException("This data migration is not reversible; restore from a database backup if you need to roll back.");
        }
    }
}
