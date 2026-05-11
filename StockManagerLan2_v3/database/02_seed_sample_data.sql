USE StockManagerLanDb;
GO

INSERT INTO dbo.Roles (RoleName)
SELECT N'Admin' WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName = N'Admin');
INSERT INTO dbo.Roles (RoleName)
SELECT N'User' WHERE NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName = N'User');
GO

INSERT INTO dbo.Categories (CategoryName)
SELECT v.Name
FROM (VALUES
    (N'أجهزة'),
    (N'طابعات'),
    (N'مستلزمات مكتبية'),
    (N'شبكات'),
    (N'أثاث مكتبي')
) v(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Categories c WHERE c.CategoryName = v.Name);
GO

INSERT INTO dbo.Units (UnitName)
SELECT v.Name
FROM (VALUES
    (N'قطعة'),
    (N'علبة'),
    (N'رزمة'),
    (N'متر'),
    (N'لتر')
) v(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Units u WHERE u.UnitName = v.Name);
GO

DECLARE @AdminRoleId INT = (SELECT RoleId FROM dbo.Roles WHERE RoleName = N'Admin');
DECLARE @UserRoleId INT = (SELECT RoleId FROM dbo.Roles WHERE RoleName = N'User');

INSERT INTO dbo.Users (Username, FullName, PasswordHash, PasswordSalt, RoleId, IsActive, CreatedAt)
SELECT N'admin', N'مدير النظام', N'uVzaqjH4yIHA1PsC+wiywpICvSK2oSGbt3/Vc6f92js=', N'YWRtaW5zYWx0MTIzNDU2Nw==', @AdminRoleId, 1, GETDATE()
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin');

INSERT INTO dbo.Users (Username, FullName, PasswordHash, PasswordSalt, RoleId, IsActive, CreatedAt)
SELECT N'user1', N'مستخدم عادي', N'HlU104pGdC7QiDmn5irfqnt8rgPSocUnpsFTpinKL6A=', N'dXNlcjFzYWx0MTIzNDU2Nw==', @UserRoleId, 1, GETDATE()
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'user1');
GO

DECLARE @UnitPiece INT = (SELECT UnitId FROM dbo.Units WHERE UnitName = N'قطعة');
DECLARE @UnitBox INT = (SELECT UnitId FROM dbo.Units WHERE UnitName = N'علبة');
DECLARE @CatDevices INT = (SELECT CategoryId FROM dbo.Categories WHERE CategoryName = N'أجهزة');
DECLARE @CatPrinters INT = (SELECT CategoryId FROM dbo.Categories WHERE CategoryName = N'طابعات');
DECLARE @CatOffice INT = (SELECT CategoryId FROM dbo.Categories WHERE CategoryName = N'مستلزمات مكتبية');
DECLARE @CatNetwork INT = (SELECT CategoryId FROM dbo.Categories WHERE CategoryName = N'شبكات');
DECLARE @CatFurniture INT = (SELECT CategoryId FROM dbo.Categories WHERE CategoryName = N'أثاث مكتبي');

INSERT INTO dbo.Products (InternalCode, ProductName, ProductCode, CategoryId, CurrentQuantity, PurchasePrice, SalePrice, MinimumStock, UnitId, Notes, CreatedAt, UpdatedAt)
SELECT v.InternalCode, v.ProductName, v.ProductCode, v.CategoryId, v.CurrentQuantity, v.PurchasePrice, v.SalePrice, v.MinimumStock, v.UnitId, v.Notes, GETDATE(), GETDATE()
FROM (VALUES
    (N'PRD-1001', N'حاسوب مكتبي Dell OptiPlex', N'DELL-OPT-01', @CatDevices, 8, 450000, 520000, 3, @UnitPiece, N'أجهزة الإدارة'),
    (N'PRD-1002', N'شاشة 24 بوصة', N'MON-24-01', @CatDevices, 12, 65000, 78000, 4, @UnitPiece, N'شاشات LED'),
    (N'PRD-1003', N'طابعة ليزر HP', N'HP-LJ-01', @CatPrinters, 3, 110000, 128000, 2, @UnitPiece, N'طابعة مشتركة'),
    (N'PRD-1004', N'حبر طابعة أسود', N'TONER-BLK-01', @CatPrinters, 5, 18000, 24000, 3, @UnitPiece, N'مستلزمات دورية'),
    (N'PRD-1005', N'ورق A4', N'PAPER-A4-01', @CatOffice, 30, 2500, 3500, 10, @UnitBox, N'رزم ورق'),
    (N'PRD-1006', N'أقلام حبر أزرق', N'PEN-BLU-01', @CatOffice, 40, 200, 350, 15, @UnitBox, N'علب أقلام'),
    (N'PRD-1007', N'مجلدات أرشفة', N'FILE-ARC-01', @CatOffice, 9, 900, 1400, 5, @UnitBox, N'ألوان متنوعة'),
    (N'PRD-1008', N'راوتر Mikrotik', N'RTR-MK-01', @CatNetwork, 4, 38000, 47000, 2, @UnitPiece, N'شبكة داخلية'),
    (N'PRD-1009', N'سويتش 24 منفذ', N'SW-24-01', @CatNetwork, 2, 42000, 52000, 2, @UnitPiece, N'غرفة الشبكة'),
    (N'PRD-1010', N'كرسي مكتبي', N'CHAIR-01', @CatFurniture, 6, 23000, 29000, 3, @UnitPiece, N'كرسي دوار'),
    (N'PRD-1011', N'مكتب خشبي', N'DESK-01', @CatFurniture, 4, 58000, 70000, 2, @UnitPiece, N'مكاتب فردية'),
    (N'PRD-1012', N'لوحة مفاتيح USB', N'KB-USB-01', @CatDevices, 11, 2500, 4200, 4, @UnitPiece, N'إكسسوار'),
    (N'PRD-1013', N'فأرة USB', N'MOUSE-USB-01', @CatDevices, 15, 1500, 2800, 5, @UnitPiece, N'إكسسوار'),
    (N'PRD-1014', N'موزع كهربائي', N'POWER-01', @CatDevices, 7, 1800, 2600, 3, @UnitPiece, N'حماية كهربائية'),
    (N'PRD-1015', N'كابل شبكة CAT6', N'LAN-CAT6-01', @CatNetwork, 20, 900, 1400, 8, @UnitPiece, N'أطوال مختلفة')
) v(InternalCode, ProductName, ProductCode, CategoryId, CurrentQuantity, PurchasePrice, SalePrice, MinimumStock, UnitId, Notes)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Products p WHERE p.ProductCode = v.ProductCode);
GO

DECLARE @AdminUserId INT = (SELECT UserId FROM dbo.Users WHERE Username = N'admin');

IF NOT EXISTS (SELECT 1 FROM dbo.StockMovements)
BEGIN
    INSERT INTO dbo.StockMovements (ProductId, MovementType, Quantity, MovementDate, CreatedByUserId, Notes)
    SELECT TOP 10 ProductId, N'IN', 5, DATEADD(DAY, -1, GETDATE()), @AdminUserId, N'إدخال أولي'
    FROM dbo.Products
    ORDER BY ProductId;

    INSERT INTO dbo.StockMovements (ProductId, MovementType, Quantity, MovementDate, CreatedByUserId, Notes)
    SELECT TOP 5 ProductId, N'OUT', 2, GETDATE(), @AdminUserId, N'صرف داخلي'
    FROM dbo.Products
    ORDER BY ProductId;
END
GO
