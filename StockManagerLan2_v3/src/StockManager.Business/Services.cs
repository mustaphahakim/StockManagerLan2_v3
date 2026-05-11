using StockManager.Common;
using StockManager.Data;
using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StockManager.Business
{
    public sealed class InventoryService
    {
        private readonly InventoryRepository _repository;
        private readonly ServerSettings _settings;

        public InventoryService(InventoryRepository repository, ServerSettings settings)
        {
            _repository = repository;
            _settings = settings;
        }

        public LoginResponse Login(LoginRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
            {
                throw new AppException("يرجى إدخال اسم المستخدم وكلمة المرور.");
            }

            try
            {
                AppLogger.Info("LOGIN", "Login attempt for username '" + request.Username.Trim() + "'.");
                var user = _repository.ValidateUser(request.Username.Trim(), request.Password);
                var token = SessionStore.Create(new SessionInfo { UserId = user.UserId, Username = user.Username, RoleName = user.RoleName });
                AppLogger.Info("LOGIN", "Login succeeded for username '" + user.Username + "'.");
                return new LoginResponse
                {
                    Token = token,
                    UserId = user.UserId,
                    Username = user.Username,
                    FullName = user.FullName,
                    RoleName = user.RoleName
                };
            }
            catch (Exception ex)
            {
                AppLogger.Error("LOGIN", "Login failed for username '" + request.Username.Trim() + "'.", ex);
                throw;
            }
        }

        public DashboardSummaryDto GetDashboardSummary() { return _repository.GetDashboardSummary(); }
        public List<ProductDto> GetProducts(ProductFilterRequest filter) { return _repository.GetProducts(filter ?? new ProductFilterRequest()); }
        public List<StockMovementDto> GetMovements(MovementFilterRequest filter) { return _repository.GetMovements(filter ?? new MovementFilterRequest()); }
        public List<LookupItemDto> GetCategories() { return _repository.GetCategories(); }
        public List<LookupItemDto> GetUnits() { return _repository.GetUnits(); }

        public StockMovementDto CreateMovement(StockMovementRequest request, SessionInfo session)
        {
            ValidateMovement(request, true);
            return _repository.CreateMovement(request, NormalizeMovementType(request.MovementType), session.UserId);
        }

        public StockMovementDto ApproveMovement(MovementDecisionRequest request, SessionInfo session)
        {
            EnsureMovementApprover(session);
            if (request == null || request.MovementId <= 0)
            {
                throw new AppException("الحركة المطلوبة غير صالحة.");
            }

            return _repository.ApproveMovement(request.MovementId, session.UserId, request.Notes);
        }

        public StockMovementDto RejectMovement(MovementDecisionRequest request, SessionInfo session)
        {
            EnsureMovementApprover(session);
            if (request == null || request.MovementId <= 0)
            {
                throw new AppException("الحركة المطلوبة غير صالحة.");
            }

            if (string.IsNullOrWhiteSpace(request.RejectionReason))
            {
                throw new AppException("سبب الرفض مطلوب.");
            }

            return _repository.RejectMovement(request.MovementId, session.UserId, request.RejectionReason, request.Notes);
        }

        public void DeleteMovement(int movementId, SessionInfo session)
        {
            EnsureAdmin(session);
            if (movementId <= 0)
            {
                throw new AppException("الحركة المطلوبة غير صالحة.");
            }

            _repository.DeleteMovement(movementId, session.UserId);
        }

        public void DeleteAllMovements(SessionInfo session)
        {
            EnsureAdmin(session);
            _repository.DeleteAllMovements(session.UserId);
        }

        public ProductDto CreateProduct(CreateProductRequest request, SessionInfo session)
        {
            EnsureAdmin(session);
            ValidateProduct(request);
            return _repository.CreateProduct(request, session.UserId);
        }

        public ProductDto UpdateProduct(UpdateProductRequest request, SessionInfo session)
        {
            EnsureAdmin(session);
            if (request == null || request.ProductId <= 0)
            {
                throw new AppException("المنتج المطلوب غير صالح.");
            }

            ValidateProduct(request);
            return _repository.UpdateProduct(request, session.UserId);
        }

        public void DeleteProduct(int id, SessionInfo session)
        {
            EnsureAdmin(session);
            _repository.DeleteProduct(id, session.UserId);
        }

        public void AddStock(StockMovementRequest request, SessionInfo session)
        {
            ValidateMovement(request, false);
            _repository.ExecuteStockMovement(AppConstants.MovementIn, request, session.UserId);
        }

        public void RemoveStock(StockMovementRequest request, SessionInfo session)
        {
            ValidateMovement(request, false);
            _repository.ExecuteStockMovement(AppConstants.MovementOut, request, session.UserId);
        }

        public List<UserDto> GetUsers(SessionInfo session)
        {
            EnsureAdmin(session);
            return _repository.GetUsers();
        }

        public UserDto CreateUser(CreateUserRequest request, SessionInfo session)
        {
            EnsureAdmin(session);
            if (request == null || string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Password))
            {
                throw new AppException("يرجى إدخال بيانات المستخدم كاملة.");
            }

            if (!new[] { AppConstants.RoleAdmin, AppConstants.RoleUser, AppConstants.RoleStorekeeper, AppConstants.RoleMaterialAccountant }.Contains(request.RoleName))
            {
                throw new AppException("الدور المطلوب غير مدعوم.");
            }

            return _repository.CreateUser(request, session.UserId);
        }

        public string CreateBackup(BackupRequest request, SessionInfo session)
        {
            EnsureAdmin(session);
            return _repository.CreateBackup(_settings, request == null ? null : request.BackupFileName);
        }

        public void RestoreBackup(RestoreRequest request, SessionInfo session)
        {
            EnsureAdmin(session);
            if (request == null || string.IsNullOrWhiteSpace(request.BackupFullPath))
            {
                throw new AppException("يرجى تحديد ملف النسخة الاحتياطية.");
            }

            _repository.RestoreBackup(_settings, request.BackupFullPath);
        }

        public string ExportProductsCsv(ProductFilterRequest filter)
        {
            var rows = new List<string[]> { new[] { "المعرف", "الاسم", "الكود", "الصنف", "الكمية", "سعر الشراء", "سعر البيع", "الحد الأدنى", "الوحدة", "ناقص", "ملاحظات" } };
            rows.AddRange(GetProducts(filter).Select(p => new[]
            {
                p.ProductId.ToString(),
                p.ProductName,
                p.ProductCode,
                p.CategoryName,
                p.CurrentQuantity.ToString("0.##"),
                p.PurchasePrice.ToString("0.##"),
                p.SalePrice.ToString("0.##"),
                p.MinimumStock.ToString("0.##"),
                p.UnitName,
                p.IsLowStock ? "نعم" : "لا",
                p.Notes
            }));
            return CsvExporter.Export(rows);
        }

        public string ExportMovementsCsv(MovementFilterRequest filter)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "رقم الحركة", "المادة", "رمز المادة", "نوع الحركة", "الكمية", "المورد", "نوع الوثيقة", "رقم الوثيقة",
                    "الحالة", "التاريخ", "أنشأها", "صادق عليها", "تاريخ المصادقة", "سبب الرفض", "ملاحظات"
                }
            };

            rows.AddRange(GetMovements(filter).Select(m => new[]
            {
                m.MovementId.ToString(),
                m.ProductName,
                m.ProductCode,
                m.MovementType,
                m.Quantity.ToString("0.##"),
                m.Supplier ?? string.Empty,
                m.DocumentType,
                m.DocumentNumber,
                m.Status,
                m.MovementDate.ToString("yyyy-MM-dd HH:mm"),
                m.CreatedBy,
                m.ApprovedBy,
                m.ApprovedAt.HasValue ? m.ApprovedAt.Value.ToString("yyyy-MM-dd HH:mm") : string.Empty,
                m.RejectionReason,
                m.Notes
            }));
            return CsvExporter.Export(rows);
        }

        public static SessionInfo EnsureSession(string token)
        {
            var session = SessionStore.Get(token);
            if (session == null)
            {
                throw new AppException("الجلسة غير صالحة. يرجى تسجيل الدخول من جديد.", 401);
            }
            return session;
        }

        public static void EnsureAdmin(SessionInfo session)
        {
            if (!string.Equals(session.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                throw new AppException("هذه العملية متاحة للمدير فقط.", 403);
            }
        }

        public static void EnsureMovementApprover(SessionInfo session)
        {
            if (string.Equals(session.RoleName, AppConstants.RoleAdmin, StringComparison.OrdinalIgnoreCase)
                || string.Equals(session.RoleName, AppConstants.RoleMaterialAccountant, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            throw new AppException("المصادقة على الحركات متاحة للمدير أو محاسب المواد فقط.", 403);
        }

        private static void ValidateProduct(CreateProductRequest request)
        {
            if (request == null) throw new AppException("بيانات المنتج غير صحيحة.");
            if (string.IsNullOrWhiteSpace(request.ProductName)) throw new AppException("اسم المنتج مطلوب.");
            if (string.IsNullOrWhiteSpace(request.ProductCode)) throw new AppException("كود المنتج مطلوب.");
            if (request.CategoryId <= 0) throw new AppException("يرجى اختيار الصنف.");
            if (request.CurrentQuantity < 0 || request.MinimumStock < 0 || request.PurchasePrice < 0 || request.SalePrice < 0)
            {
                throw new AppException("لا يمكن إدخال قيم سالبة.");
            }
        }

        private static string NormalizeMovementType(string movementType)
        {
            if (string.IsNullOrWhiteSpace(movementType))
            {
                throw new AppException("نوع الحركة مطلوب.");
            }

            if (string.Equals(movementType, AppConstants.MovementIn, StringComparison.OrdinalIgnoreCase))
            {
                return AppConstants.MovementIn;
            }

            if (string.Equals(movementType, AppConstants.MovementOut, StringComparison.OrdinalIgnoreCase))
            {
                return AppConstants.MovementOut;
            }

            if (string.Equals(movementType, AppConstants.MovementOutFinal, StringComparison.OrdinalIgnoreCase))
            {
                return AppConstants.MovementOutFinal;
            }

            throw new AppException("نوع الحركة غير مدعوم.");
        }

        private static void ValidateMovement(StockMovementRequest request, bool requireMovementType)
        {
            if (request == null || request.ProductId <= 0) throw new AppException("المنتج المطلوب غير صالح.");
            if (request.Quantity <= 0) throw new AppException("يجب أن تكون الكمية أكبر من صفر.");
            if (requireMovementType)
            {
                NormalizeMovementType(request.MovementType);
            }
        }
    }
}
