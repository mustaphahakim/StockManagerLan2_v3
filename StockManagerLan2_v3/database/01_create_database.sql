USE master;
GO

IF DB_ID(N'StockManagerLanDb') IS NULL
BEGIN
    CREATE DATABASE StockManagerLanDb;
END
GO

USE StockManagerLanDb;
GO

IF OBJECT_ID(N'dbo.AuditLogs', N'U') IS NOT NULL DROP TABLE dbo.AuditLogs;
IF OBJECT_ID(N'dbo.StockMovements', N'U') IS NOT NULL DROP TABLE dbo.StockMovements;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.Units', N'U') IS NOT NULL DROP TABLE dbo.Units;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles
(
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    RoleName NVARCHAR(50) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Categories
(
    CategoryId INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(150) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Units
(
    UnitId INT IDENTITY(1,1) PRIMARY KEY,
    UnitName NVARCHAR(100) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Users
(
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    FullName NVARCHAR(150) NOT NULL,
    PasswordHash NVARCHAR(256) NOT NULL,
    PasswordSalt NVARCHAR(256) NOT NULL,
    RoleId INT NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (GETDATE()),
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId)
);
GO

CREATE TABLE dbo.Products
(
    ProductId INT IDENTITY(1,1) PRIMARY KEY,
    InternalCode NVARCHAR(50) NOT NULL UNIQUE,
    ProductName NVARCHAR(200) NOT NULL,
    ProductCode NVARCHAR(100) NOT NULL UNIQUE,
    CategoryId INT NOT NULL,
    CurrentQuantity DECIMAL(18,2) NOT NULL CONSTRAINT DF_Products_CurrentQuantity DEFAULT (0),
    PurchasePrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_Products_PurchasePrice DEFAULT (0),
    SalePrice DECIMAL(18,2) NOT NULL CONSTRAINT DF_Products_SalePrice DEFAULT (0),
    MinimumStock DECIMAL(18,2) NOT NULL CONSTRAINT DF_Products_MinimumStock DEFAULT (0),
    UnitId INT NULL,
    Notes NVARCHAR(500) NULL,
    IsDeleted BIT NOT NULL CONSTRAINT DF_Products_IsDeleted DEFAULT (0),
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_Products_CreatedAt DEFAULT (GETDATE()),
    UpdatedAt DATETIME NOT NULL CONSTRAINT DF_Products_UpdatedAt DEFAULT (GETDATE()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT FK_Products_Units FOREIGN KEY (UnitId) REFERENCES dbo.Units(UnitId)
);
GO

CREATE TABLE dbo.StockMovements
(
    MovementId INT IDENTITY(1,1) PRIMARY KEY,
    ProductId INT NOT NULL,
    MovementType NVARCHAR(10) NOT NULL,
    Quantity DECIMAL(18,2) NOT NULL,
    MovementDate DATETIME NOT NULL CONSTRAINT DF_StockMovements_MovementDate DEFAULT (GETDATE()),
    CreatedByUserId INT NOT NULL,
    Notes NVARCHAR(500) NULL,
    CONSTRAINT FK_StockMovements_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId),
    CONSTRAINT FK_StockMovements_Users FOREIGN KEY (CreatedByUserId) REFERENCES dbo.Users(UserId)
);
GO

CREATE TABLE dbo.AuditLogs
(
    AuditLogId INT IDENTITY(1,1) PRIMARY KEY,
    ActionType NVARCHAR(100) NOT NULL,
    EntityName NVARCHAR(100) NOT NULL,
    EntityId INT NOT NULL,
    PerformedByUserId INT NOT NULL,
    Notes NVARCHAR(500) NULL,
    CreatedAt DATETIME NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (GETDATE()),
    CONSTRAINT FK_AuditLogs_Users FOREIGN KEY (PerformedByUserId) REFERENCES dbo.Users(UserId)
);
GO

CREATE INDEX IX_Products_ProductName ON dbo.Products(ProductName);
CREATE INDEX IX_Products_ProductCode ON dbo.Products(ProductCode);
CREATE INDEX IX_StockMovements_MovementDate ON dbo.StockMovements(MovementDate DESC);
CREATE INDEX IX_StockMovements_ProductId ON dbo.StockMovements(ProductId);
GO

IF OBJECT_ID(N'dbo.sp_ProcessStockMovement', N'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_ProcessStockMovement;
GO

CREATE PROCEDURE dbo.sp_ProcessStockMovement
    @ProductId INT,
    @MovementType NVARCHAR(10),
    @Quantity DECIMAL(18,2),
    @UserId INT,
    @Notes NVARCHAR(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @Quantity <= 0
    BEGIN
        RAISERROR(N'يجب أن تكون الكمية أكبر من صفر.', 16, 1);
        RETURN;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @CurrentQuantity DECIMAL(18,2);

        SELECT @CurrentQuantity = CurrentQuantity
        FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
        WHERE ProductId = @ProductId AND IsDeleted = 0;

        IF @CurrentQuantity IS NULL
        BEGIN
            RAISERROR(N'المنتج المطلوب غير موجود.', 16, 1);
        END;

        IF @MovementType = N'OUT' AND @CurrentQuantity < @Quantity
        BEGIN
            RAISERROR(N'لا يمكن إخراج كمية أكبر من المتوفر.', 16, 1);
        END;

        UPDATE dbo.Products
        SET CurrentQuantity =
            CASE
                WHEN @MovementType = N'IN' THEN CurrentQuantity + @Quantity
                ELSE CurrentQuantity - @Quantity
            END,
            UpdatedAt = GETDATE()
        WHERE ProductId = @ProductId;

        INSERT INTO dbo.StockMovements (ProductId, MovementType, Quantity, MovementDate, CreatedByUserId, Notes)
        VALUES (@ProductId, @MovementType, @Quantity, GETDATE(), @UserId, @Notes);

        INSERT INTO dbo.AuditLogs (ActionType, EntityName, EntityId, PerformedByUserId, Notes, CreatedAt)
        VALUES
        (
            CASE WHEN @MovementType = N'IN' THEN N'STOCK_IN' ELSE N'STOCK_OUT' END,
            N'Products',
            @ProductId,
            @UserId,
            @Notes,
            GETDATE()
        );

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO
