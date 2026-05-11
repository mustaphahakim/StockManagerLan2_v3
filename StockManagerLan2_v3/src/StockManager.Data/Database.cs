using StockManager.Common;
using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;

namespace StockManager.Data
{
    public sealed class SqlDatabase
    {
        private readonly string _connectionString;

        public SqlDatabase(string connectionString)
        {
            _connectionString = connectionString;
        }

        public SqlConnection OpenConnection()
        {
            try
            {
                AppLogger.Info("SQL", "Opening SQL connection with connection string: " + MaskConnectionString(_connectionString));
                var connection = new SqlConnection(_connectionString);
                connection.Open();
                AppLogger.Info("SQL", "SQL connection opened successfully.");
                return connection;
            }
            catch (Exception ex)
            {
                AppLogger.Error("SQL", "Failed to open SQL connection.", ex);
                throw;
            }
        }

        /*
        private ProductDto TryRestoreDeletedProduct(SqlConnection connection, CreateProductRequest request, string internalCode, int userId)
        {
            using (var findCommand = new SqlCommand(@"
SELECT TOP 1 ProductId
FROM Products
WHERE IsDeleted = 1
AND
(
    (@ProductCode IS NOT NULL AND ProductCode = @ProductCode)
    OR
    (@InternalCode IS NOT NULL AND InternalCode = @InternalCode)
)
ORDER BY CASE WHEN @ProductCode IS NOT NULL AND ProductCode = @ProductCode THEN 0 ELSE 1 END;", connection))
            {
                findCommand.Parameters.AddWithValue("@ProductCode", ToDbValue(request.ProductCode));
                findCommand.Parameters.AddWithValue("@InternalCode", ToDbValue(internalCode));

                var productIdValue = findCommand.ExecuteScalar();
                if (productIdValue == null || productIdValue == DBNull.Value)
                {
                    return null;
                }

                var productId = Convert.ToInt32(productIdValue, CultureInfo.InvariantCulture);
                using (var restoreCommand = new SqlCommand(@"
UPDATE Products
SET InternalCode = @InternalCode,
    ProductName = @ProductName,
    ProductCode = @ProductCode,
    CategoryId = @CategoryId,
    CurrentQuantity = @CurrentQuantity,
    PurchasePrice = @PurchasePrice,
    SalePrice = @SalePrice,
    MinimumStock = @MinimumStock,
    UnitId = @UnitId,
    Notes = @Notes,
    CreatedAt = COALESCE(@CreatedAtOverride, CreatedAt),
    UpdatedAt = GETDATE(),
    IsDeleted = 0
WHERE ProductId = @ProductId;", connection))
                {
                    restoreCommand.Parameters.AddWithValue("@ProductId", productId);
                    restoreCommand.Parameters.AddWithValue("@InternalCode", internalCode);
                    restoreCommand.Parameters.AddWithValue("@ProductName", request.ProductName);
                    restoreCommand.Parameters.AddWithValue("@ProductCode", request.ProductCode);
                    restoreCommand.Parameters.AddWithValue("@CategoryId", request.CategoryId);
                    restoreCommand.Parameters.AddWithValue("@CurrentQuantity", request.CurrentQuantity);
                    restoreCommand.Parameters.AddWithValue("@PurchasePrice", request.PurchasePrice);
                    restoreCommand.Parameters.AddWithValue("@SalePrice", request.SalePrice);
                    restoreCommand.Parameters.AddWithValue("@MinimumStock", request.MinimumStock);
                    restoreCommand.Parameters.AddWithValue("@UnitId", ToDbValue(request.UnitId));
                    restoreCommand.Parameters.AddWithValue("@Notes", ToDbValue(request.Notes));
                    restoreCommand.Parameters.AddWithValue("@CreatedAtOverride", ToDbValue(request.CreatedAtOverride));
                    restoreCommand.ExecuteNonQuery();
                }

                LogAudit(connection, userId, "RESTORE_PRODUCT", "Products", productId, "تمت إعادة تفعيل المنتج أثناء الاستيراد.");
                return GetProductById(connection, productId);
            }
        }

        */
        private static string MaskConnectionString(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return "<empty>";
            }

            var parts = connectionString.Split(';');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].TrimStart().StartsWith("Password=", StringComparison.OrdinalIgnoreCase))
                {
                    parts[i] = "Password=***";
                }
            }

            return string.Join(";", parts);
        }
    }

    public sealed class InventoryRepository
    {
        private readonly SqlDatabase _database;

        public InventoryRepository(SqlDatabase database)
        {
            _database = database;
        }

        public void EnsureMovementWorkflowSchema()
        {
            using (var connection = _database.OpenConnection())
            {
                ExecuteSchemaCommand(connection, @"
IF COL_LENGTH('dbo.StockMovements', 'DocumentType') IS NULL
    ALTER TABLE dbo.StockMovements ADD DocumentType NVARCHAR(100) NULL;");

                ExecuteSchemaCommand(connection, @"
IF COL_LENGTH('dbo.StockMovements', 'DocumentNumber') IS NULL
    ALTER TABLE dbo.StockMovements ADD DocumentNumber NVARCHAR(100) NULL;");

                ExecuteSchemaCommand(connection, @"
IF COL_LENGTH('dbo.StockMovements', 'Status') IS NULL
    ALTER TABLE dbo.StockMovements ADD Status NVARCHAR(30) NULL;");

                ExecuteSchemaCommand(connection, @"
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.StockMovements') AND name = 'Status')
BEGIN
    UPDATE dbo.StockMovements
    SET Status = 'APPROVED'
    WHERE Status IS NULL OR LTRIM(RTRIM(Status)) = '';
END");

                ExecuteSchemaCommand(connection, @"
IF COL_LENGTH('dbo.StockMovements', 'ApprovedByUserId') IS NULL
    ALTER TABLE dbo.StockMovements ADD ApprovedByUserId INT NULL;");

                ExecuteSchemaCommand(connection, @"
IF COL_LENGTH('dbo.StockMovements', 'ApprovedAt') IS NULL
    ALTER TABLE dbo.StockMovements ADD ApprovedAt DATETIME NULL;");

                ExecuteSchemaCommand(connection, @"
IF COL_LENGTH('dbo.StockMovements', 'RejectionReason') IS NULL
    ALTER TABLE dbo.StockMovements ADD RejectionReason NVARCHAR(500) NULL;");

                ExecuteSchemaCommand(connection, @"
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.StockMovements') AND name = 'Status')
    AND NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.StockMovements') AND name = 'DF_StockMovements_Status')
BEGIN
    ALTER TABLE dbo.StockMovements ADD CONSTRAINT DF_StockMovements_Status DEFAULT ('APPROVED') FOR Status;
END");

                ExecuteSchemaCommand(connection, @"
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_StockMovements_ApprovedByUsers')
BEGIN
    ALTER TABLE dbo.StockMovements
    ADD CONSTRAINT FK_StockMovements_ApprovedByUsers FOREIGN KEY (ApprovedByUserId) REFERENCES dbo.Users(UserId);
END");

                ExecuteSchemaCommand(connection, @"
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName = 'Storekeeper')
    INSERT INTO dbo.Roles (RoleName) VALUES ('Storekeeper');");

                ExecuteSchemaCommand(connection, @"
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE RoleName = 'MaterialAccountant')
    INSERT INTO dbo.Roles (RoleName) VALUES ('MaterialAccountant');");

                // الإجراء sp_ProcessStockMovement موجود ومعدل في SQL يدوياً،
                // لذلك لا نعيد حذفه وإنشاءه من هنا حتى لا يحدث خطأ syntax.

                //ExecuteSchemaCommand(connection, @"
                //IF OBJECT_ID(N'dbo.sp_ProcessStockMovement', N'P') IS NOT NULL
                //    DROP PROCEDURE dbo.sp_ProcessStockMovement;");

                //ExecuteSchemaCommand(connection, @"
                //EXEC('
                //CREATE PROCEDURE dbo.sp_ProcessStockMovement
                //    @ProductId INT,
                //    @MovementType NVARCHAR(10),
                //    @Quantity DECIMAL(18,2),
                //    @UserId INT,
                //    @Notes NVARCHAR(500) = NULL,
                //    @Supplier NVARCHAR(255) = NULL
                //AS
                //BEGIN
                //    SET NOCOUNT ON;
                //
                //    IF @Quantity <= 0
                //    BEGIN
                //        RAISERROR(N''''يجب أن تكون الكمية أكبر من صفر.'''', 16, 1);
                //        RETURN;
                //    END;
                //
                //    BEGIN TRY
                //        BEGIN TRANSACTION;
                //
                //        DECLARE @CurrentQuantity DECIMAL(18,2);
                //
                //        SELECT @CurrentQuantity = CurrentQuantity
                //        FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
                //        WHERE ProductId = @ProductId AND IsDeleted = 0;
                //
                //        IF @CurrentQuantity IS NULL
                //            RAISERROR(N''''المنتج المطلوب غير موجود.'''', 16, 1);
                //
                //        IF (@MovementType = N''''OUT'''' OR @MovementType = N''''OUT_FINAL'''') AND @CurrentQuantity < @Quantity
                //            RAISERROR(N''''لا يمكن إخراج كمية أكبر من المتوفر.'''', 16, 1);
                //
                //        UPDATE dbo.Products
                //        SET CurrentQuantity =
                //            CASE
                //                WHEN @MovementType = N''''IN'''' THEN CurrentQuantity + @Quantity
                //                ELSE CurrentQuantity - @Quantity
                //            END,
                //            UpdatedAt = GETDATE()
                //        WHERE ProductId = @ProductId;
                //
                //        INSERT INTO dbo.StockMovements
                //        (
                //            ProductId,
                //            MovementType,
                //            Quantity,
                //            MovementDate,
                //            CreatedByUserId,
                //            Notes,
                //            DocumentType,
                //            DocumentNumber,
                //            Status,
                //            ApprovedByUserId,
                //            ApprovedAt,
                //            RejectionReason,
                //            Supplier
                //        )
                //        VALUES
                //        (
                //            @ProductId,
                //            @MovementType,
                //            @Quantity,
                //            GETDATE(),
                //            @UserId,
                //            @Notes,
                //            NULL,
                //            NULL,
                //            N''''APPROVED'''',
                //            @UserId,
                //            GETDATE(),
                //            NULL,
                //            @Supplier
                //        );
                //
                //        INSERT INTO dbo.AuditLogs (ActionType, EntityName, EntityId, PerformedByUserId, Notes, CreatedAt)
                //        VALUES
                //        (
                //            CASE
                //                WHEN @MovementType = N''''IN'''' THEN N''''STOCK_IN''''
                //                WHEN @MovementType = N''''OUT_FINAL'''' THEN N''''STOCK_OUT_FINAL''''
                //                ELSE N''''STOCK_OUT''''
                //            END,
                //            N''''Products'''',
                //            @ProductId,
                //            @UserId,
                //            @Notes,
                //            GETDATE()
                //        );
                //
                //        COMMIT TRANSACTION;
                //    END TRY
                //    BEGIN CATCH
                //        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
                //        THROW;
                //    END CATCH
                //END');");
            }
        }
        public UserDto ValidateUser(string username, string password)
        {
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(@"
SELECT TOP 1 u.UserId, u.Username, u.FullName, r.RoleName, u.PasswordHash, u.PasswordSalt, u.IsActive, u.CreatedAt
FROM Users u
INNER JOIN Roles r ON r.RoleId = u.RoleId
WHERE u.Username = @Username;", connection))
            {
                command.Parameters.AddWithValue("@Username", username);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        throw new AppException("اسم المستخدم أو كلمة المرور غير صحيحة.", 401);
                    }

                    if (!reader.GetBoolean(reader.GetOrdinal("IsActive")))
                    {
                        throw new AppException("هذا المستخدم معطل.", 403);
                    }

                    var salt = reader["PasswordSalt"].ToString();
                    var hash = reader["PasswordHash"].ToString();
                    if (!PasswordHasher.VerifyPassword(password, salt, hash))
                    {
                        throw new AppException("اسم المستخدم أو كلمة المرور غير صحيحة.", 401);
                    }

                    return new UserDto
                    {
                        UserId = Convert.ToInt32(reader["UserId"], CultureInfo.InvariantCulture),
                        Username = reader["Username"].ToString(),
                        FullName = reader["FullName"].ToString(),
                        RoleName = reader["RoleName"].ToString(),
                        IsActive = true,
                        CreatedAt = Convert.ToDateTime(reader["CreatedAt"], CultureInfo.InvariantCulture)
                    };
                }
            }
        }

        public DashboardSummaryDto GetDashboardSummary()
        {
            var summary = new DashboardSummaryDto { RecentMovements = new List<StockMovementDto>() };

            using (var connection = _database.OpenConnection())
            {
                using (var command = new SqlCommand(@"
SELECT COUNT(*) AS ProductCount,
SUM(CASE WHEN CurrentQuantity <= MinimumStock THEN 1 ELSE 0 END) AS LowStockCount
FROM Products
WHERE IsDeleted = 0;", connection))
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        summary.ProductCount = reader["ProductCount"] == DBNull.Value ? 0 : Convert.ToInt32(reader["ProductCount"], CultureInfo.InvariantCulture);
                        summary.LowStockCount = reader["LowStockCount"] == DBNull.Value ? 0 : Convert.ToInt32(reader["LowStockCount"], CultureInfo.InvariantCulture);
                    }
                }

                using (var command = new SqlCommand(@"
SELECT
SUM(CASE WHEN Status = 'APPROVED' AND MovementType = 'IN' THEN Quantity ELSE 0 END) AS TotalInToday,
SUM(CASE WHEN Status = 'APPROVED' AND (MovementType = 'OUT' OR MovementType = 'OUT_FINAL') THEN Quantity ELSE 0 END) AS TotalOutToday
FROM StockMovements
WHERE CAST(MovementDate AS DATE) = CAST(GETDATE() AS DATE);", connection))
                using (var reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        summary.TotalInToday = reader["TotalInToday"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalInToday"], CultureInfo.InvariantCulture);
                        summary.TotalOutToday = reader["TotalOutToday"] == DBNull.Value ? 0 : Convert.ToDecimal(reader["TotalOutToday"], CultureInfo.InvariantCulture);
                    }
                }

                using (var command = new SqlCommand(@"
SELECT TOP 10 sm.MovementId, sm.ProductId, p.ProductName, p.ProductCode, p.InternalCode, sm.MovementType, sm.Quantity, sm.MovementDate,
       u.Username, u.Username AS CreatedBy,
       approver.Username AS ApprovedBy, sm.ApprovedAt, sm.RejectionReason, sm.Notes
FROM StockMovements sm
INNER JOIN Products p ON p.ProductId = sm.ProductId
INNER JOIN Users u ON u.UserId = sm.CreatedByUserId
LEFT JOIN Users approver ON approver.UserId = sm.ApprovedByUserId
ORDER BY sm.MovementDate DESC;", connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        summary.RecentMovements.Add(MapMovement(reader));
                    }
                }
            }

            return summary;
        }

        public List<ProductDto> GetProducts(ProductFilterRequest filter)
        {
            var products = new List<ProductDto>();

            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(@"
SELECT p.ProductId, p.InternalCode, p.ProductName, p.ProductCode, p.CategoryId, c.CategoryName, p.CurrentQuantity,
       p.PurchasePrice, p.SalePrice, p.MinimumStock, p.UnitId, u.UnitName, p.Notes, p.CreatedAt, p.UpdatedAt,
       CASE WHEN p.CurrentQuantity <= p.MinimumStock THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsLowStock,
       p.RowVersion
FROM Products p
INNER JOIN Categories c ON c.CategoryId = p.CategoryId
LEFT JOIN Units u ON u.UnitId = p.UnitId
WHERE p.IsDeleted = 0
AND (@Name IS NULL OR p.ProductName LIKE '%' + @Name + '%')
AND (@ProductCode IS NULL OR p.ProductCode LIKE '%' + @ProductCode + '%')
AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
AND (@LowStockOnly IS NULL OR (@LowStockOnly = 1 AND p.CurrentQuantity <= p.MinimumStock) OR (@LowStockOnly = 0))
ORDER BY p.ProductName ASC;", connection))
            {
                command.Parameters.AddWithValue("@Name", ToDbValue(filter == null ? null : filter.Name));
                command.Parameters.AddWithValue("@ProductCode", ToDbValue(filter == null ? null : filter.ProductCode));
                command.Parameters.AddWithValue("@CategoryId", ToDbValue(filter == null ? (int?)null : filter.CategoryId));
                command.Parameters.AddWithValue("@LowStockOnly", ToDbValue(filter == null ? (bool?)null : filter.LowStockOnly));

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        products.Add(MapProduct(reader));
                    }
                }
            }

            return products;
        }

        public ProductDto CreateProduct(CreateProductRequest request, int userId)
        {
            using (var connection = _database.OpenConnection())
            {
                var internalCode = string.IsNullOrWhiteSpace(request.InternalCode)
                    ? "PRD-" + DateTime.Now.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant()
                    : request.InternalCode.Trim();

                var restoredProduct = TryRestoreDeletedProduct(connection, request, internalCode, userId);
                if (restoredProduct != null)
                {
                    return restoredProduct;
                }

                using (var command = new SqlCommand(@"
INSERT INTO Products (InternalCode, ProductName, ProductCode, CategoryId, CurrentQuantity, PurchasePrice, SalePrice, MinimumStock, UnitId, Notes, CreatedAt, UpdatedAt)
VALUES (@InternalCode, @ProductName, @ProductCode, @CategoryId, @CurrentQuantity, @PurchasePrice, @SalePrice, @MinimumStock, @UnitId, @Notes, COALESCE(@CreatedAtOverride, GETDATE()), GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS INT);", connection))
                {
                    command.Parameters.AddWithValue("@InternalCode", internalCode);
                    command.Parameters.AddWithValue("@ProductName", request.ProductName);
                    command.Parameters.AddWithValue("@ProductCode", request.ProductCode);
                    command.Parameters.AddWithValue("@CategoryId", request.CategoryId);
                    command.Parameters.AddWithValue("@CurrentQuantity", request.CurrentQuantity);
                    command.Parameters.AddWithValue("@PurchasePrice", request.PurchasePrice);
                    command.Parameters.AddWithValue("@SalePrice", request.SalePrice);
                    command.Parameters.AddWithValue("@MinimumStock", request.MinimumStock);
                    command.Parameters.AddWithValue("@UnitId", ToDbValue(request.UnitId));
                    command.Parameters.AddWithValue("@Notes", ToDbValue(request.Notes));
                    command.Parameters.AddWithValue("@CreatedAtOverride", ToDbValue(request.CreatedAtOverride));

                    var id = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                    LogAudit(connection, userId, "CREATE_PRODUCT", "Products", id, "تمت إضافة منتج جديد.");
                    return GetProductById(connection, id);
                }
            }
        }

        private ProductDto TryRestoreDeletedProduct(SqlConnection connection, CreateProductRequest request, string internalCode, int userId)
        {
            using (var findCommand = new SqlCommand(@"
SELECT TOP 1 ProductId
FROM Products
WHERE IsDeleted = 1
AND
(
    (@ProductCode IS NOT NULL AND ProductCode = @ProductCode)
    OR
    (@InternalCode IS NOT NULL AND InternalCode = @InternalCode)
)
ORDER BY CASE WHEN @ProductCode IS NOT NULL AND ProductCode = @ProductCode THEN 0 ELSE 1 END;", connection))
            {
                findCommand.Parameters.AddWithValue("@ProductCode", ToDbValue(request.ProductCode));
                findCommand.Parameters.AddWithValue("@InternalCode", ToDbValue(internalCode));

                var productIdValue = findCommand.ExecuteScalar();
                if (productIdValue == null || productIdValue == DBNull.Value)
                {
                    return null;
                }

                var productId = Convert.ToInt32(productIdValue, CultureInfo.InvariantCulture);
                using (var restoreCommand = new SqlCommand(@"
UPDATE Products
SET InternalCode = @InternalCode,
    ProductName = @ProductName,
    ProductCode = @ProductCode,
    CategoryId = @CategoryId,
    CurrentQuantity = @CurrentQuantity,
    PurchasePrice = @PurchasePrice,
    SalePrice = @SalePrice,
    MinimumStock = @MinimumStock,
    UnitId = @UnitId,
    Notes = @Notes,
    CreatedAt = COALESCE(@CreatedAtOverride, CreatedAt),
    UpdatedAt = GETDATE(),
    IsDeleted = 0
WHERE ProductId = @ProductId;", connection))
                {
                    restoreCommand.Parameters.AddWithValue("@ProductId", productId);
                    restoreCommand.Parameters.AddWithValue("@InternalCode", internalCode);
                    restoreCommand.Parameters.AddWithValue("@ProductName", request.ProductName);
                    restoreCommand.Parameters.AddWithValue("@ProductCode", request.ProductCode);
                    restoreCommand.Parameters.AddWithValue("@CategoryId", request.CategoryId);
                    restoreCommand.Parameters.AddWithValue("@CurrentQuantity", request.CurrentQuantity);
                    restoreCommand.Parameters.AddWithValue("@PurchasePrice", request.PurchasePrice);
                    restoreCommand.Parameters.AddWithValue("@SalePrice", request.SalePrice);
                    restoreCommand.Parameters.AddWithValue("@MinimumStock", request.MinimumStock);
                    restoreCommand.Parameters.AddWithValue("@UnitId", ToDbValue(request.UnitId));
                    restoreCommand.Parameters.AddWithValue("@Notes", ToDbValue(request.Notes));
                    restoreCommand.Parameters.AddWithValue("@CreatedAtOverride", ToDbValue(request.CreatedAtOverride));
                    restoreCommand.ExecuteNonQuery();
                }

                LogAudit(connection, userId, "RESTORE_PRODUCT", "Products", productId, "تمت إعادة تفعيل المنتج أثناء الاستيراد.");
                return GetProductById(connection, productId);
            }
        }

        public ProductDto UpdateProduct(UpdateProductRequest request, int userId)
        {
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(@"
UPDATE Products
SET InternalCode = COALESCE(NULLIF(@InternalCode, ''), InternalCode),
    ProductName = @ProductName,
    ProductCode = @ProductCode,
    CategoryId = @CategoryId,
    PurchasePrice = @PurchasePrice,
    SalePrice = @SalePrice,
    MinimumStock = @MinimumStock,
    UnitId = @UnitId,
    Notes = @Notes,
    UpdatedAt = GETDATE()
WHERE ProductId = @ProductId AND IsDeleted = 0;", connection))
            {
                command.Parameters.AddWithValue("@ProductId", request.ProductId);
                command.Parameters.AddWithValue("@InternalCode", ToDbValue(request.InternalCode == null ? null : request.InternalCode.Trim()));
                command.Parameters.AddWithValue("@ProductName", request.ProductName);
                command.Parameters.AddWithValue("@ProductCode", request.ProductCode);
                command.Parameters.AddWithValue("@CategoryId", request.CategoryId);
                command.Parameters.AddWithValue("@PurchasePrice", request.PurchasePrice);
                command.Parameters.AddWithValue("@SalePrice", request.SalePrice);
                command.Parameters.AddWithValue("@MinimumStock", request.MinimumStock);
                command.Parameters.AddWithValue("@UnitId", ToDbValue(request.UnitId));
                command.Parameters.AddWithValue("@Notes", ToDbValue(request.Notes));

                if (command.ExecuteNonQuery() == 0)
                {
                    throw new AppException("المنتج المطلوب غير موجود.");
                }

                LogAudit(connection, userId, "UPDATE_PRODUCT", "Products", request.ProductId, "تم تعديل المنتج.");
                return GetProductById(connection, request.ProductId);
            }
        }

        public void DeleteProduct(int productId, int userId)
        {
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand("UPDATE Products SET IsDeleted = 1, UpdatedAt = GETDATE() WHERE ProductId = @ProductId;", connection))
            {
                command.Parameters.AddWithValue("@ProductId", productId);
                if (command.ExecuteNonQuery() == 0)
                {
                    throw new AppException("المنتج المطلوب غير موجود.");
                }

                LogAudit(connection, userId, "DELETE_PRODUCT", "Products", productId, "تم حذف المنتج منطقيًا.");
            }
        }

        public List<StockMovementDto> GetMovements(MovementFilterRequest filter)
        {
            var movements = new List<StockMovementDto>();

            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(@"
SELECT sm.MovementId,
       sm.ProductId,
       p.ProductName,
       p.ProductCode,
       p.InternalCode,
       sm.MovementType,
       sm.Quantity,
       sm.MovementDate,
       sm.DocumentType,
       sm.DocumentNumber,
       sm.Supplier,
       sm.Status,
       u.Username,
       u.Username AS CreatedBy,
       approver.Username AS ApprovedBy,
       sm.ApprovedAt,
       sm.RejectionReason,
       sm.Notes
FROM StockMovements sm
INNER JOIN Products p ON p.ProductId = sm.ProductId
INNER JOIN Users u ON u.UserId = sm.CreatedByUserId
LEFT JOIN Users approver ON approver.UserId = sm.ApprovedByUserId
WHERE (@ProductName IS NULL OR p.ProductName LIKE '%' + @ProductName + '%')
  AND (@ProductId IS NULL OR sm.ProductId = @ProductId)
  AND (@ProductCode IS NULL OR p.ProductCode LIKE '%' + @ProductCode + '%')
  AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
  AND (@MovementType IS NULL OR sm.MovementType = @MovementType)
  AND (@Status IS NULL OR sm.Status = @Status)
  AND (@DateFrom IS NULL OR sm.MovementDate >= @DateFrom)
  AND (@DateTo IS NULL OR sm.MovementDate < DATEADD(DAY, 1, @DateTo))
  AND (@Supplier IS NULL OR sm.Supplier LIKE '%' + @Supplier + '%')
ORDER BY sm.MovementDate DESC;", connection))
            {
                command.Parameters.AddWithValue("@ProductId", ToDbValue(filter == null ? (int?)null : filter.ProductId));
                command.Parameters.AddWithValue("@ProductName", ToDbValue(filter == null ? null : filter.ProductName));
                command.Parameters.AddWithValue("@ProductCode", ToDbValue(filter == null ? null : filter.ProductCode));
                command.Parameters.AddWithValue("@CategoryId", ToDbValue(filter == null ? (int?)null : filter.CategoryId));
                command.Parameters.AddWithValue("@MovementType", ToDbValue(filter == null ? null : filter.MovementType));
                command.Parameters.AddWithValue("@Status", ToDbValue(filter == null ? null : filter.Status));
                command.Parameters.AddWithValue("@DateFrom", ToDbValue(filter == null ? (DateTime?)null : filter.DateFrom));
                command.Parameters.AddWithValue("@DateTo", ToDbValue(filter == null ? (DateTime?)null : filter.DateTo));
                command.Parameters.AddWithValue("@Supplier", ToDbValue(filter == null ? null : filter.Supplier));

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        movements.Add(MapMovement(reader));
                    }
                }
            }

            return movements;
        }

        public StockMovementDto CreateMovement(StockMovementRequest request, string movementType, int userId)
        {
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(@"
INSERT INTO StockMovements
(
    ProductId, MovementType, Quantity, MovementDate, CreatedByUserId, Notes,
    DocumentType, DocumentNumber, Status, ApprovedByUserId, ApprovedAt, RejectionReason,
    Supplier
)
VALUES
(
    @ProductId, @MovementType, @Quantity, COALESCE(@MovementDate, GETDATE()), @UserId, @Notes,
    @DocumentType, @DocumentNumber, @Status, NULL, NULL, NULL,
    @Supplier
);
SELECT CAST(SCOPE_IDENTITY() AS INT);", connection))
            {
                command.Parameters.AddWithValue("@ProductId", request.ProductId);
                command.Parameters.AddWithValue("@MovementType", movementType);
                command.Parameters.AddWithValue("@Quantity", request.Quantity);
                command.Parameters.AddWithValue("@MovementDate", ToDbValue(request.MovementDate));
                command.Parameters.AddWithValue("@UserId", userId);
                command.Parameters.AddWithValue("@Notes", ToDbValue(request.Notes));
                command.Parameters.AddWithValue("@DocumentType", ToDbValue(request.DocumentType));
                command.Parameters.AddWithValue("@DocumentNumber", ToDbValue(request.DocumentNumber));
                command.Parameters.AddWithValue("@Status", AppConstants.MovementStatusPending);
                command.Parameters.AddWithValue("@Supplier", ToDbValue(request.Supplier));
                var movementId = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                LogAudit(connection, userId, "CREATE_MOVEMENT", "StockMovements", movementId, request.Notes);
                return GetMovementById(connection, movementId);
            }
        }

        public StockMovementDto ApproveMovement(int movementId, int approverUserId, string notes)
        {
            using (var connection = _database.OpenConnection())
            {
                EnsureMovementCanBeApproved(connection, movementId);

                using (var command = new SqlCommand(@"
BEGIN TRANSACTION;

DECLARE @MovementType NVARCHAR(10);
DECLARE @ProductId INT;
DECLARE @Quantity DECIMAL(18,2);
DECLARE @CurrentQuantity DECIMAL(18,2);

SELECT
    @MovementType = sm.MovementType,
    @ProductId = sm.ProductId,
    @Quantity = sm.Quantity
FROM StockMovements sm WITH (UPDLOCK, ROWLOCK)
WHERE sm.MovementId = @MovementId;

SELECT @CurrentQuantity = CurrentQuantity
FROM Products WITH (UPDLOCK, ROWLOCK)
WHERE ProductId = @ProductId AND IsDeleted = 0;

IF @CurrentQuantity IS NULL
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR(N'المنتج المرتبط بالحركة غير موجود.', 16, 1);
    RETURN;
END;

IF (@MovementType = N'OUT' OR @MovementType = N'OUT_FINAL') AND @CurrentQuantity < @Quantity
BEGIN
    ROLLBACK TRANSACTION;
    RAISERROR(N'لا يمكن إخراج كمية أكبر من المتوفر.', 16, 1);
    RETURN;
END;

UPDATE Products
SET CurrentQuantity =
    CASE
        WHEN @MovementType = N'IN' THEN CurrentQuantity + @Quantity
        ELSE CurrentQuantity - @Quantity
    END,
    UpdatedAt = GETDATE()
WHERE ProductId = @ProductId;

UPDATE StockMovements
SET Status = @ApprovedStatus,
    ApprovedByUserId = @ApproverUserId,
    ApprovedAt = GETDATE(),
    RejectionReason = NULL,
    Notes = CASE
        WHEN @DecisionNotes IS NULL OR LTRIM(RTRIM(@DecisionNotes)) = '' THEN Notes
        WHEN Notes IS NULL OR LTRIM(RTRIM(Notes)) = '' THEN @DecisionNotes
        ELSE Notes + CHAR(13) + CHAR(10) + @DecisionNotes
    END
WHERE MovementId = @MovementId;

COMMIT TRANSACTION;", connection))
                {
                    command.Parameters.AddWithValue("@MovementId", movementId);
                    command.Parameters.AddWithValue("@ApproverUserId", approverUserId);
                    command.Parameters.AddWithValue("@ApprovedStatus", AppConstants.MovementStatusApproved);
                    command.Parameters.AddWithValue("@DecisionNotes", ToDbValue(notes));
                    command.ExecuteNonQuery();
                }

                LogAudit(connection, approverUserId, "APPROVE_MOVEMENT", "StockMovements", movementId, notes);
                return GetMovementById(connection, movementId);
            }
        }

        public StockMovementDto RejectMovement(int movementId, int approverUserId, string rejectionReason, string notes)
        {
            using (var connection = _database.OpenConnection())
            {
                EnsureMovementCanBeApproved(connection, movementId);

                using (var command = new SqlCommand(@"
UPDATE StockMovements
SET Status = @RejectedStatus,
    ApprovedByUserId = @ApproverUserId,
    ApprovedAt = GETDATE(),
    RejectionReason = @RejectionReason,
    Notes = CASE
        WHEN @DecisionNotes IS NULL OR LTRIM(RTRIM(@DecisionNotes)) = '' THEN Notes
        WHEN Notes IS NULL OR LTRIM(RTRIM(Notes)) = '' THEN @DecisionNotes
        ELSE Notes + CHAR(13) + CHAR(10) + @DecisionNotes
    END
WHERE MovementId = @MovementId;", connection))
                {
                    command.Parameters.AddWithValue("@MovementId", movementId);
                    command.Parameters.AddWithValue("@ApproverUserId", approverUserId);
                    command.Parameters.AddWithValue("@RejectedStatus", AppConstants.MovementStatusRejected);
                    command.Parameters.AddWithValue("@RejectionReason", rejectionReason);
                    command.Parameters.AddWithValue("@DecisionNotes", ToDbValue(notes));
                    if (command.ExecuteNonQuery() == 0)
                    {
                        throw new AppException("الحركة المطلوبة غير موجودة.");
                    }
                }

                LogAudit(connection, approverUserId, "REJECT_MOVEMENT", "StockMovements", movementId, rejectionReason);
                return GetMovementById(connection, movementId);
            }
        }

        public void DeleteMovement(int movementId, int userId)
        {
            using (var connection = _database.OpenConnection())
            {
                var movement = GetMovementById(connection, movementId);
                if (movement == null)
                {
                    throw new AppException("الحركة المطلوبة غير موجودة.");
                }

                if (string.Equals(movement.Status, AppConstants.MovementStatusApproved, StringComparison.OrdinalIgnoreCase))
                {
                    throw new AppException("لا يمكن حذف حركة تمت المصادقة عليها لأنها أثرت على كمية المخزون.");
                }

                using (var command = new SqlCommand("DELETE FROM StockMovements WHERE MovementId = @MovementId;", connection))
                {
                    command.Parameters.AddWithValue("@MovementId", movementId);
                    command.ExecuteNonQuery();
                }

                LogAudit(connection, userId, "DELETE_MOVEMENT", "StockMovements", movementId, movement.Notes);
            }
        }

        public void DeleteAllMovements(int userId)
        {
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand("DELETE FROM StockMovements;", connection))
            {
                var deletedRows = command.ExecuteNonQuery();
                LogAudit(connection, userId, "DELETE_ALL_MOVEMENTS", "StockMovements", 0, "DeletedRows=" + deletedRows.ToString(CultureInfo.InvariantCulture));
            }
        }

        public void ExecuteStockMovement(string movementType, StockMovementRequest request, int userId)
        {
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand("sp_ProcessStockMovement", connection))
            {
                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.AddWithValue("@ProductId", request.ProductId);
                command.Parameters.AddWithValue("@MovementType", movementType);
                command.Parameters.AddWithValue("@Quantity", request.Quantity);
                command.Parameters.AddWithValue("@UserId", userId);
                command.Parameters.AddWithValue("@Notes", ToDbValue(request.Notes));

                // السطر الجديد للمورّد
                command.Parameters.AddWithValue("@Supplier", (object?)request.Supplier ?? DBNull.Value);

                command.ExecuteNonQuery();
            }
        }
        public List<UserDto> GetUsers()
        {
            var users = new List<UserDto>();
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(@"
SELECT u.UserId, u.Username, u.FullName, r.RoleName, u.IsActive, u.CreatedAt
FROM Users u
INNER JOIN Roles r ON r.RoleId = u.RoleId
ORDER BY u.FullName;", connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    users.Add(new UserDto
                    {
                        UserId = Convert.ToInt32(reader["UserId"], CultureInfo.InvariantCulture),
                        Username = reader["Username"].ToString(),
                        FullName = reader["FullName"].ToString(),
                        RoleName = reader["RoleName"].ToString(),
                        IsActive = Convert.ToBoolean(reader["IsActive"], CultureInfo.InvariantCulture),
                        CreatedAt = Convert.ToDateTime(reader["CreatedAt"], CultureInfo.InvariantCulture)
                    });
                }
            }
            return users;
        }

        public UserDto CreateUser(CreateUserRequest request, int adminUserId)
        {
            using (var connection = _database.OpenConnection())
            {
                int roleId;
                using (var roleCommand = new SqlCommand("SELECT RoleId FROM Roles WHERE RoleName = @RoleName;", connection))
                {
                    roleCommand.Parameters.AddWithValue("@RoleName", request.RoleName);
                    var result = roleCommand.ExecuteScalar();
                    if (result == null)
                    {
                        throw new AppException("الدور المطلوب غير موجود.");
                    }
                    roleId = Convert.ToInt32(result, CultureInfo.InvariantCulture);
                }

                var salt = PasswordHasher.CreateSalt();
                var hash = PasswordHasher.HashPassword(request.Password, salt);
                using (var command = new SqlCommand(@"
INSERT INTO Users (Username, FullName, PasswordHash, PasswordSalt, RoleId, IsActive, CreatedAt)
VALUES (@Username, @FullName, @PasswordHash, @PasswordSalt, @RoleId, @IsActive, GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS INT);", connection))
                {
                    command.Parameters.AddWithValue("@Username", request.Username);
                    command.Parameters.AddWithValue("@FullName", request.FullName);
                    command.Parameters.AddWithValue("@PasswordHash", hash);
                    command.Parameters.AddWithValue("@PasswordSalt", salt);
                    command.Parameters.AddWithValue("@RoleId", roleId);
                    command.Parameters.AddWithValue("@IsActive", request.IsActive);
                    var id = Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
                    LogAudit(connection, adminUserId, "CREATE_USER", "Users", id, "تم إنشاء مستخدم جديد.");
                    return new UserDto { UserId = id, Username = request.Username, FullName = request.FullName, RoleName = request.RoleName, IsActive = request.IsActive, CreatedAt = DateTime.Now };
                }
            }
        }

        public List<LookupItemDto> GetCategories() { return GetLookup("SELECT CategoryId AS Id, CategoryName AS Name FROM Categories ORDER BY CategoryName;"); }
        public List<LookupItemDto> GetUnits() { return GetLookup("SELECT UnitId AS Id, UnitName AS Name FROM Units ORDER BY UnitName;"); }

        public string CreateBackup(ServerSettings settings, string requestedFileName)
        {
            try
            {
                FileSystemHelper.EnsureDirectory(settings.BackupFolder);
                var fileName = string.IsNullOrWhiteSpace(requestedFileName) ? string.Format(CultureInfo.InvariantCulture, "StockManagerLan-{0:yyyyMMdd-HHmmss}.bak", DateTime.Now) : requestedFileName;
                var fullPath = Path.Combine(settings.BackupFolder, fileName);
                using (var connection = _database.OpenConnection())
                using (var command = new SqlCommand(string.Format(CultureInfo.InvariantCulture, "BACKUP DATABASE [{0}] TO DISK = @Path WITH INIT, FORMAT;", settings.DatabaseName), connection))
                {
                    command.Parameters.AddWithValue("@Path", fullPath);
                    command.CommandTimeout = 0;
                    command.ExecuteNonQuery();
                }
                return fullPath;
            }
            catch (UnauthorizedAccessException)
            {
                throw new AppException("تعذر إنشاء ملف النسخة الاحتياطية في المجلد المحدد. يرجى التحقق من صلاحيات الكتابة على مجلد النسخ الاحتياطية.");
            }
            catch (SqlException ex)
            {
                if (ContainsSqlMessage(ex, "operating system error", "cannot open backup device"))
                {
                    throw new AppException("تعذر إنشاء النسخة الاحتياطية في المسار المحدد. يرجى التحقق من صلاحيات SQL Server ومجلد النسخ الاحتياطية.");
                }

                throw;
            }
        }

        public void RestoreBackup(ServerSettings settings, string backupFullPath)
        {
            if (string.IsNullOrWhiteSpace(backupFullPath))
            {
                throw new AppException("يرجى تحديد ملف نسخة احتياطية صالح.");
            }

            if (!File.Exists(backupFullPath))
            {
                throw new AppException("ملف النسخة الاحتياطية المحدد غير موجود. يرجى اختيار ملف صحيح ثم إعادة المحاولة.");
            }

            try
            {
                using (var connection = _database.OpenConnection())
                using (var command = new SqlCommand(string.Format(CultureInfo.InvariantCulture, @"
ALTER DATABASE [{0}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [{0}] FROM DISK = @Path WITH REPLACE;
ALTER DATABASE [{0}] SET MULTI_USER;", settings.DatabaseName), connection))
                {
                    command.Parameters.AddWithValue("@Path", backupFullPath);
                    command.CommandTimeout = 0;
                    command.ExecuteNonQuery();
                }
            }
            catch (SqlException ex)
            {
                if (ex.Number == 3110 || ContainsSqlMessage(ex, "not authorized to restore", "n'est pas autorisé à restaurer"))
                {
                    throw new AppException("حساب قاعدة البيانات الحالي لا يملك صلاحية استرجاع النسخة الاحتياطية. يجب تنفيذ الاسترجاع بحساب SQL Server يملك صلاحية RESTORE DATABASE.");
                }

                if (ex.Number == 3201 || ContainsSqlMessage(ex, "cannot open backup device", "impossible d'ouvrir le périphérique de sauvegarde"))
                {
                    throw new AppException("تعذر الوصول إلى ملف النسخة الاحتياطية المحدد. تأكد من أن الملف موجود وأن خدمة SQL Server تستطيع قراءته.");
                }

                if (ex.Number == 3241 || ContainsSqlMessage(ex, "media family", "incorrectly formed", "the file on device", "headeronly"))
                {
                    throw new AppException("الملف المحدد ليس نسخة احتياطية صالحة لقاعدة البيانات أو أن محتواه تالف. يرجى اختيار ملف backup صحيح.");
                }

                throw;
            }
            catch (UnauthorizedAccessException)
            {
                throw new AppException("تعذر قراءة ملف النسخة الاحتياطية المحدد. تأكد من صلاحيات الوصول إلى الملف ثم أعد المحاولة.");
            }
        }

        private static bool ContainsSqlMessage(SqlException ex, params string[] fragments)
        {
            var message = ex == null ? string.Empty : ex.Message ?? string.Empty;
            foreach (var fragment in fragments)
            {
                if (!string.IsNullOrWhiteSpace(fragment) && message.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private List<LookupItemDto> GetLookup(string sql)
        {
            var list = new List<LookupItemDto>();
            using (var connection = _database.OpenConnection())
            using (var command = new SqlCommand(sql, connection))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    list.Add(new LookupItemDto { Id = Convert.ToInt32(reader["Id"], CultureInfo.InvariantCulture), Name = reader["Name"].ToString() });
                }
            }
            return list;
        }

        private ProductDto GetProductById(SqlConnection connection, int productId)
        {
            using (var command = new SqlCommand(@"
SELECT p.ProductId, p.InternalCode, p.ProductName, p.ProductCode, p.CategoryId, c.CategoryName, p.CurrentQuantity,
       p.PurchasePrice, p.SalePrice, p.MinimumStock, p.UnitId, u.UnitName, p.Notes, p.CreatedAt, p.UpdatedAt,
       CASE WHEN p.CurrentQuantity <= p.MinimumStock THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsLowStock,
       p.RowVersion
FROM Products p
INNER JOIN Categories c ON c.CategoryId = p.CategoryId
LEFT JOIN Units u ON u.UnitId = p.UnitId
WHERE p.ProductId = @ProductId;", connection))
            {
                command.Parameters.AddWithValue("@ProductId", productId);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read()) throw new AppException("المنتج المطلوب غير موجود.");
                    return MapProduct(reader);
                }
            }
        }

        private static void ExecuteSchemaCommand(SqlConnection connection, string sql)
        {
            using (var command = new SqlCommand(sql, connection))
            {
                command.ExecuteNonQuery();
            }
        }

        private StockMovementDto GetMovementById(SqlConnection connection, int movementId)
        {
            using (var command = new SqlCommand(@"
SELECT sm.MovementId, sm.ProductId, p.ProductName, p.ProductCode, sm.MovementType, sm.Quantity, sm.MovementDate,
       sm.DocumentType, sm.DocumentNumber, sm.Status,
       u.Username, u.Username AS CreatedBy,
       approver.Username AS ApprovedBy, sm.ApprovedAt, sm.RejectionReason, sm.Notes
FROM StockMovements sm
INNER JOIN Products p ON p.ProductId = sm.ProductId
INNER JOIN Users u ON u.UserId = sm.CreatedByUserId
LEFT JOIN Users approver ON approver.UserId = sm.ApprovedByUserId
WHERE sm.MovementId = @MovementId;", connection))
            {
                command.Parameters.AddWithValue("@MovementId", movementId);
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        throw new AppException("الحركة المطلوبة غير موجودة.");
                    }

                    return MapMovement(reader);
                }
            }
        }

        private static void EnsureMovementCanBeApproved(SqlConnection connection, int movementId)
        {
            using (var command = new SqlCommand("SELECT Status FROM StockMovements WHERE MovementId = @MovementId;", connection))
            {
                command.Parameters.AddWithValue("@MovementId", movementId);
                var result = command.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                {
                    throw new AppException("الحركة المطلوبة غير موجودة.");
                }

                var status = result.ToString();
                if (!string.Equals(status, AppConstants.MovementStatusPending, StringComparison.OrdinalIgnoreCase))
                {
                    throw new AppException("يمكن المصادقة أو الرفض على الحركات التي ما زالت في انتظار المصادقة فقط.");
                }
            }
        }

        private void LogAudit(SqlConnection connection, int userId, string actionType, string entityName, int entityId, string notes)
        {
            using (var command = new SqlCommand(@"
INSERT INTO AuditLogs (ActionType, EntityName, EntityId, PerformedByUserId, Notes, CreatedAt)
VALUES (@ActionType, @EntityName, @EntityId, @PerformedByUserId, @Notes, GETDATE());", connection))
            {
                command.Parameters.AddWithValue("@ActionType", actionType);
                command.Parameters.AddWithValue("@EntityName", entityName);
                command.Parameters.AddWithValue("@EntityId", entityId);
                command.Parameters.AddWithValue("@PerformedByUserId", userId);
                command.Parameters.AddWithValue("@Notes", ToDbValue(notes));
                command.ExecuteNonQuery();
            }
        }

        private static object ToDbValue(object value) { return value ?? DBNull.Value; }

        private static ProductDto MapProduct(IDataRecord reader)
        {
            return new ProductDto
            {
                ProductId = Convert.ToInt32(reader["ProductId"], CultureInfo.InvariantCulture),
                InternalCode = reader["InternalCode"].ToString(),
                ProductName = reader["ProductName"].ToString(),
                ProductCode = reader["ProductCode"].ToString(),
                CategoryId = Convert.ToInt32(reader["CategoryId"], CultureInfo.InvariantCulture),
                CategoryName = reader["CategoryName"].ToString(),
                CurrentQuantity = Convert.ToDecimal(reader["CurrentQuantity"], CultureInfo.InvariantCulture),
                PurchasePrice = Convert.ToDecimal(reader["PurchasePrice"], CultureInfo.InvariantCulture),
                SalePrice = Convert.ToDecimal(reader["SalePrice"], CultureInfo.InvariantCulture),
                MinimumStock = Convert.ToDecimal(reader["MinimumStock"], CultureInfo.InvariantCulture),
                UnitId = reader["UnitId"] == DBNull.Value ? (int?)null : Convert.ToInt32(reader["UnitId"], CultureInfo.InvariantCulture),
                UnitName = reader["UnitName"] == DBNull.Value ? null : reader["UnitName"].ToString(),
                Notes = reader["Notes"] == DBNull.Value ? null : reader["Notes"].ToString(),
                CreatedAt = Convert.ToDateTime(reader["CreatedAt"], CultureInfo.InvariantCulture),
                UpdatedAt = Convert.ToDateTime(reader["UpdatedAt"], CultureInfo.InvariantCulture),
                IsLowStock = Convert.ToBoolean(reader["IsLowStock"], CultureInfo.InvariantCulture),
                RowVersion = (byte[])reader["RowVersion"]
            };
        }

        private static string ExtractRgeFromProductCode(string productCode)
        {
            if (string.IsNullOrWhiteSpace(productCode))
                return null;

            // مثال: لو الكود على شكل "RGE123-XYZ-2025" نرجّع الجزء الأول قبل '-'
            var parts = productCode.Split('-');
            if (parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]))
                return parts[0].Trim();

            return null;
        }


        private static bool HasColumn(IDataRecord reader, string columnName)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }




        private static StockMovementDto MapMovement(IDataRecord reader)
        {
            var productCode = reader["ProductCode"] == DBNull.Value
                ? null
                : reader["ProductCode"].ToString();

            var internalCode = HasColumn(reader, "InternalCode") && reader["InternalCode"] != DBNull.Value
                ? reader["InternalCode"].ToString()
                : null;

            var rge = ExtractRgeFromProductCode(productCode);

            return new StockMovementDto
            {
                MovementId = Convert.ToInt32(reader["MovementId"], CultureInfo.InvariantCulture),
                ProductId = Convert.ToInt32(reader["ProductId"], CultureInfo.InvariantCulture),
                ProductName = reader["ProductName"].ToString(),
                ProductCode = productCode,
                InternalCode = internalCode,
                Rge = rge,
                MovementType = reader["MovementType"].ToString(),
                Quantity = Convert.ToDecimal(reader["Quantity"], CultureInfo.InvariantCulture),
                MovementDate = Convert.ToDateTime(reader["MovementDate"], CultureInfo.InvariantCulture),

                // الحماية هنا
                DocumentType = HasColumn(reader, "DocumentType") && reader["DocumentType"] != DBNull.Value
          ? reader["DocumentType"].ToString()
          : null,

                DocumentNumber = HasColumn(reader, "DocumentNumber") && reader["DocumentNumber"] != DBNull.Value
          ? reader["DocumentNumber"].ToString()
          : null,

                Supplier = HasColumn(reader, "Supplier") && reader["Supplier"] != DBNull.Value
          ? reader["Supplier"].ToString()
          : null,

                Status = HasColumn(reader, "Status") && reader["Status"] != DBNull.Value
          ? reader["Status"].ToString()
          : AppConstants.MovementStatusApproved,

                Username = reader["Username"].ToString(),
                CreatedBy = HasColumn(reader, "CreatedBy") && reader["CreatedBy"] != DBNull.Value
          ? reader["CreatedBy"].ToString()
          : reader["Username"].ToString(),

                ApprovedBy = HasColumn(reader, "ApprovedBy") && reader["ApprovedBy"] != DBNull.Value
          ? reader["ApprovedBy"].ToString()
          : null,

                ApprovedAt = HasColumn(reader, "ApprovedAt") && reader["ApprovedAt"] != DBNull.Value
          ? Convert.ToDateTime(reader["ApprovedAt"], CultureInfo.InvariantCulture)
          : (DateTime?)null,

                RejectionReason = HasColumn(reader, "RejectionReason") && reader["RejectionReason"] != DBNull.Value
          ? reader["RejectionReason"].ToString()
          : null,

                Notes = HasColumn(reader, "Notes") && reader["Notes"] != DBNull.Value
          ? reader["Notes"].ToString()
          : null
            };
        }
    }
}
