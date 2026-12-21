namespace WMS.Practice.Tests;

/// <summary>
/// A small dataset built to hit the edge cases listed in section 5 of UserGuide/Backend_Aggregation_Endpoints.md.
///
/// Warehouse WH1 locations (all 10 x 10 x 10 = 1000 unless noted; M1 uses 10 per packet and 1 volume per packet):
///   A.1.1    94.9 %   L1  M1 9490          (occupied)
///   A.1.1.1  empty                          (child of A.1.1)
///   A.1.10   95.0 %   L2  M1 9500          (full; must NOT match prefix A.1.1)
///   B.1.1   105.0 %   L3  M1 10500         (full, over capacity)
///   B.1.2    no dimensions  L4 M2 50       (occupied, missing dimensions)
///   B.1.3    L5 M3 20, M3 has no PacketSize (occupied, sublotsWithoutVolume = 1)
///   B.1.4    empty, holds L6 (M1, IsBlocked) with 0 stock
/// Warehouse WH2 has no locations.
///
/// Logs (M1, WH1): L1 +20000 receipt (11-05), -100 issue (11-10), issue stored positive 30 (11-12), -50 adjustment (11-25);
///                 L2 +9500 receipt (11-20). M2/L4: +500 receipt (11-05), -450 issue (11-12). L3 and L5 have stock but no logs.
/// </summary>
public static class SeedData
{
    public const string Sql = """
        INSERT INTO "Warehouses" ("WarehouseId","WarehouseName") VALUES ('WH1','Main Warehouse'),('WH2','Empty Warehouse');

        INSERT INTO "Locations" ("LocationId","WarehouseId") VALUES
          ('A.1.1','WH1'),('A.1.1.1','WH1'),('A.1.10','WH1'),('B.1.1','WH1'),('B.1.2','WH1'),('B.1.3','WH1'),('B.1.4','WH1');

        INSERT INTO "LocationProperties" ("PropertyId","PropertyName","PropertyValue","UnitOfMeasure","LocationId")
        SELECT l || '-' || p, p, '10', 'Meter', l
        FROM unnest(ARRAY['A.1.1','A.1.1.1','A.1.10','B.1.1','B.1.3','B.1.4']) AS l,
             unnest(ARRAY['Length','Width','Height']) AS p;

        INSERT INTO "MaterialClasses" ("MaterialClassId","MaterialClassName") VALUES ('MC1','Metal'),('MC2','Consumable');

        INSERT INTO "Materials" ("MaterialId","MaterialName","MaterialClassId") VALUES
          ('M1','Steel','MC1'),('M2','Bolt','MC1'),('M3','Glue','MC2'),('M4','Wire','MC2');

        INSERT INTO "MaterialProperties" ("PropertyId","PropertyName","PropertyValue","UnitOfMeasure","MaterialId") VALUES
          ('M1-U','Unit','kg','None','M1'),('M1-P','PacketSize','10','None','M1'),('M1-V','VolumePacket','1','None','M1'),
          ('M2-U','Unit','pcs','None','M2'),('M2-P','PacketSize','10','None','M2'),('M2-V','VolumePacket','0.1','None','M2'),
          ('M2-MIN','MinimumStockLevel','1000','None','M2'),
          ('M3-U','Unit','None','None','M3'),('M3-P','PacketSize','abc','None','M3'),
          ('M4-U','Unit','m','None','M4'),('M4-MIN','MinimumStockLevel','5','None','M4');

        INSERT INTO "MaterialLots" ("LotNumber","LotStatus","ExistingQuantity","MaterialId") VALUES
          ('L1','Done',9490,'M1'),('L2','Done',9500,'M1'),('L3','Done',10500,'M1'),
          ('L4','Done',50,'M2'),('L5','Done',20,'M3'),('L6','IsBlocked',0,'M1');

        INSERT INTO "MaterialSubLots" ("MaterialSubLotId","SubLotStatus","ExistingQuantity","UnitOfMeasure","LocationId","LotNumber") VALUES
          ('SL1','Done',9490,'Kilogram','A.1.1','L1'),
          ('SL2','Done',9500,'Kilogram','A.1.10','L2'),
          ('SL3','Done',10500,'Kilogram','B.1.1','L3'),
          ('SL4','Done',50,'Piece','B.1.2','L4'),
          ('SL5','Done',20,'Liter','B.1.3','L5'),
          ('SL6','IsBlocked',0,'Kilogram','B.1.4','L6');

        INSERT INTO "EmployeeClasses" ("EmployeeClassId","EmployeeClassName") VALUES ('EC1','Clerk');
        INSERT INTO "Employees" ("EmployeeId","EmployeeName","EmployeeClassId") VALUES ('E1','Alice','EC1');
        INSERT INTO "Suppliers" ("SupplierId","SupplierName","Address","ContactDetails") VALUES ('S1','Acme Supply','-','-');
        INSERT INTO "Customers" ("CustomerId","CustomerName","Address","ContactDetails") VALUES ('C1','Beta Customer','-','-');

        INSERT INTO "InventoryReceipts" ("InventoryReceiptId","ReceiptDate","ReceiptStatus","SupplierId","EmployeeId","WarehouseId") VALUES
          ('R1','2026-11-05 10:00','Done','S1','E1','WH1'),
          ('R2','2026-11-20 09:00','Done','S1','E1','WH1'),
          ('R3','2026-12-02 08:00','Pending','S1','E1','WH1');
        INSERT INTO "InventoryReceiptEntries" ("InventoryReceiptEntryId","PurchaseOrderNumber","MaterialId","MaterialName","Note","ImportedQuantity","LotNumber","InventoryReceiptId") VALUES
          ('RE1','PO-100','M1','Steel','',20000,'L1','R1'),
          ('RE2','PO-100','M2','Bolt','',500,'L4','R1'),
          ('RE3','PO-200','M1','Steel','',9500,'L2','R2');

        INSERT INTO "InventoryIssues" ("InventoryIssueId","IssueDate","IssueStatus","CustomerId","EmployeeId","WarehouseId") VALUES
          ('I1','2026-11-10 14:00','Done','C1','E1','WH1'),
          ('I2','2026-12-01 14:00','Pending','C1','E1','WH1');
        INSERT INTO "InventoryIssueEntries" ("InventoryIssueEntryId","PurchaseOrderNumber","RequestedQuantity","Note","MaterialId","MaterialName","IssueLotId","InventoryIssueId") VALUES
          ('IE1','SO-1',100,'','M1','Steel','IL1','I1'),
          ('IE2','SO-2',25,'','M2','Bolt','IL2','I2');
        INSERT INTO "IssueLots" ("IssueLotId","RequestedQuantity","LotStatus","MaterialLotId","InventoryIssueEntryId","MaterialId") VALUES
          ('IL1',100,'Done','L1','IE1','M1'),
          ('IL2',25,'Cancelled','L4','IE2','M2');

        INSERT INTO "InventoryLogs" ("InventoryLogId","TransactionDate","TransactionType","PreviousQuantity","ChangedQuantity","AfterQuantity","Note","LotNumber","WarehouseId") VALUES
          ('LG1','2026-11-05 10:00','Receipt',0,20000,20000,'','L1','WH1'),
          ('LG2','2026-11-10 14:00','Issue',20000,-100,19900,'','L1','WH1'),
          ('LG3','2026-11-12 09:00','Issue',19900,30,19870,'stored positive','L1','WH1'),
          ('LG4','2026-11-20 09:00','Receipt',0,9500,9500,'','L2','WH1'),
          ('LG5','2026-11-25 09:00','Adjustment',19870,-50,19820,'','L1','WH1'),
          ('LG6','2026-11-05 10:00','Receipt',0,500,500,'','L4','WH1'),
          ('LG7','2026-11-12 09:00','Issue',500,-450,50,'','L4','WH1');

        INSERT INTO "StockTakes" ("StockTakeId","AdjustmentDate","PreviousQuantity","AdjustedQuantity","Reason","Status","Type","Note","LotNumber","EmployeeId","WarehouseId") VALUES
          ('ST1','2026-11-28 10:00',9500,9490,'Recount','Done','Periodic','recount A.1.1','L1','E1','WH1'),
          ('ST2','2026-12-05 10:00',9500,9400,'Damaged','Pending','Random','water damage','L2','E1','WH1');
        INSERT INTO "StockTakeSubLots" ("StockTakeSubLotId","LocationId","MaterialSubLotId","PreviousQuantity","AdjustedQuantity","QuantityDifference","StockTakeId") VALUES
          ('STS1','A.1.1','SL1',9500,9490,-10,'ST1'),
          ('STS2','A.1.10','SL2',9500,9400,-100,'ST2');

        INSERT INTO "StockLocationHistories" ("StockLocationHistoryId","MaterialSubLotId","LotNumber","LocationId","Quantity","MovementType","EventDate") VALUES
          ('H1','SL1','L1','A.1.1',9500,'Inbound','2026-11-05 10:00'),
          ('H2','SL1','L1','A.1.1',10,'Outbound','2026-11-12 09:00'),
          ('H3','SL1','L1','A.1.1',20,'Outbound','2026-11-20 09:00');
        """;
}
