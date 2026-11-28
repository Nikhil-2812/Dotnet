USE [Team6DotNetDb];
GO

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

BEGIN TRANSACTION;

DECLARE @now datetime2 = SYSUTCDATETIME();

INSERT INTO dbo.Categories (Name, Description, IsActive, CreatedAt, UpdatedAt)
SELECT demo.Name, demo.Description, 1, @now, @now
FROM (VALUES
    (N'Demo - Computing Equipment', N'Demo laptops, monitors, and related computing equipment.'),
    (N'Demo - Cables & Accessories', N'Demo cables, adapters, and shared accessories.'),
    (N'Demo - Presentation Equipment', N'Demo projectors and meeting-room equipment.'),
    (N'Demo - Office Furniture', N'Demo furniture and shared office equipment.')
) AS demo(Name, Description)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Categories AS existing
    WHERE existing.Name = demo.Name
);

INSERT INTO dbo.Assets (
    AssetTag, Name, Description, CategoryId, IsSerialized, QuantityOnHand,
    Status, Condition, Location, PurchaseDate, WarrantyEndDate, UnitCost,
    CurrentAssigneeUserId, IsSensitive, CreatedAt, UpdatedAt
)
SELECT demo.AssetTag, demo.Name, demo.Description, category.Id,
       demo.IsSerialized, demo.QuantityOnHand, demo.Status, demo.Condition,
       demo.Location, demo.PurchaseDate, demo.WarrantyEndDate, demo.UnitCost,
       NULL, 0, demo.CreatedAt, demo.CreatedAt
FROM (VALUES
    (N'DEMO-AST-001', N'Business Laptop', N'Standard laptop for office productivity.', N'Demo - Computing Equipment', 1, 1, N'Available', N'Good', N'HQ - Storage Room', CONVERT(datetime2, '2026-01-12'), CONVERT(datetime2, '2028-01-12'), CONVERT(decimal(18,2), 1299.00), CONVERT(datetime2, '2026-01-12')),
    (N'DEMO-AST-002', N'24-inch Monitor', N'External monitor for a shared workstation.', N'Demo - Computing Equipment', 1, 1, N'Available', N'Excellent', N'HQ - IT Desk', CONVERT(datetime2, '2026-02-04'), CONVERT(datetime2, '2028-02-04'), CONVERT(decimal(18,2), 249.99), CONVERT(datetime2, '2026-02-04')),
    (N'DEMO-AST-003', N'USB-C Cable Pack', N'Bulk stock of USB-C charging and data cables.', N'Demo - Cables & Accessories', 0, 8, N'Available', N'Good', N'Warehouse A - Shelf 3', CONVERT(datetime2, '2026-03-15'), NULL, CONVERT(decimal(18,2), 12.50), CONVERT(datetime2, '2026-03-15')),
    (N'DEMO-AST-004', N'Meeting Room Projector', N'Projector used for training and meeting rooms.', N'Demo - Presentation Equipment', 1, 1, N'UnderMaintenance', N'Fair', N'HQ - Meeting Room 2', CONVERT(datetime2, '2025-11-20'), CONVERT(datetime2, '2027-11-20'), CONVERT(decimal(18,2), 899.00), CONVERT(datetime2, '2026-06-01')),
    (N'DEMO-AST-005', N'Ergonomic Office Chair', N'Adjustable chair available for shared workspaces.', N'Demo - Office Furniture', 0, 6, N'Available', N'Good', N'HQ - Floor 2', CONVERT(datetime2, '2026-05-08'), NULL, CONVERT(decimal(18,2), 185.00), CONVERT(datetime2, '2026-05-08')),
    (N'DEMO-AST-006', N'Retired Desktop Computer', N'Legacy desktop retained in the asset register for reporting.', N'Demo - Computing Equipment', 1, 0, N'Retired', N'Poor', N'Warehouse B', CONVERT(datetime2, '2024-08-10'), NULL, CONVERT(decimal(18,2), 650.00), CONVERT(datetime2, '2026-04-01'))
) AS demo(AssetTag, Name, Description, CategoryName, IsSerialized, QuantityOnHand, Status, Condition, Location, PurchaseDate, WarrantyEndDate, UnitCost, CreatedAt)
INNER JOIN dbo.Categories AS category ON category.Name = demo.CategoryName
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Assets AS existing
    WHERE existing.AssetTag = demo.AssetTag
);

INSERT INTO dbo.StockThresholds (AssetId, CategoryId, LowStockQuantity, ReorderQuantityHint)
SELECT asset.Id, NULL, 10, 30
FROM dbo.Assets AS asset
WHERE asset.AssetTag = N'DEMO-AST-003'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.StockThresholds AS existing
      WHERE existing.AssetId = asset.Id
  );

INSERT INTO dbo.MaintenanceRecords (
    AssetId, ScheduledDate, CompletedDate, Status, Description,
    AssignedTo, Cost, Notes, CreatedAt, UpdatedAt
)
SELECT asset.Id, '2026-10-24', NULL, N'Scheduled',
       N'Clean lens and inspect projector lamp before next training session.',
       N'Facilities Team', 45.00, N'Demo maintenance record.', @now, @now
FROM dbo.Assets AS asset
WHERE asset.AssetTag = N'DEMO-AST-004'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MaintenanceRecords AS existing
      WHERE existing.AssetId = asset.Id
        AND existing.Description = N'Clean lens and inspect projector lamp before next training session.'
  );

INSERT INTO dbo.MaintenanceRecords (
    AssetId, ScheduledDate, CompletedDate, Status, Description,
    AssignedTo, Cost, Notes, CreatedAt, UpdatedAt
)
SELECT asset.Id, '2026-07-10', '2026-07-11', N'Completed',
       N'Firmware and battery health check.',
       N'IT Support', 25.00, N'Demo completed maintenance record.', @now, @now
FROM dbo.Assets AS asset
WHERE asset.AssetTag = N'DEMO-AST-001'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.MaintenanceRecords AS existing
      WHERE existing.AssetId = asset.Id
        AND existing.Description = N'Firmware and battery health check.'
  );

INSERT INTO dbo.Organisations (
    Name, Code, ContactName, ContactEmail, ContactPhone,
    AddressLine1, City, Region, PostalCode, Country, IsActive, CreatedAt, UpdatedAt
)
SELECT demo.Name, demo.Code, demo.ContactName, demo.ContactEmail, demo.ContactPhone,
       demo.AddressLine1, demo.City, demo.Region, demo.PostalCode, demo.Country,
       1, @now, @now
FROM (VALUES
    (N'Demo Northwind Operations', N'DEMO-NORTHWIND', N'Operations Desk', N'operations@northwind.example', N'+1 555 0100', N'100 Market Street', N'Seattle', N'WA', N'98101', N'United States'),
    (N'Demo Regional Office', N'DEMO-REGIONAL', N'Facilities Coordinator', N'facilities@example.test', N'+1 555 0142', N'42 Cedar Avenue', N'Portland', N'OR', N'97201', N'United States')
) AS demo(Name, Code, ContactName, ContactEmail, ContactPhone, AddressLine1, City, Region, PostalCode, Country)
WHERE NOT EXISTS (
    SELECT 1
    FROM dbo.Organisations AS existing
    WHERE existing.Code = demo.Code
       OR existing.Name = demo.Name
);

COMMIT TRANSACTION;

SELECT
    (SELECT COUNT(*) FROM dbo.Categories WHERE Name LIKE N'Demo - %') AS DemoCategories,
    (SELECT COUNT(*) FROM dbo.Assets WHERE AssetTag LIKE N'DEMO-AST-%') AS DemoAssets,
    (SELECT COUNT(*) FROM dbo.StockThresholds AS threshold
     INNER JOIN dbo.Assets AS asset ON asset.Id = threshold.AssetId
     WHERE asset.AssetTag LIKE N'DEMO-AST-%') AS DemoStockThresholds,
    (SELECT COUNT(*) FROM dbo.MaintenanceRecords AS maintenance
     INNER JOIN dbo.Assets AS asset ON asset.Id = maintenance.AssetId
     WHERE asset.AssetTag LIKE N'DEMO-AST-%') AS DemoMaintenanceRecords,
    (SELECT COUNT(*) FROM dbo.Organisations WHERE Code LIKE N'DEMO-%') AS DemoOrganisations;
GO
