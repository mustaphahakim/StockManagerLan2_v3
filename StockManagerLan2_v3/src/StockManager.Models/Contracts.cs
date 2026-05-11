using System;
using System.Collections.Generic;

namespace StockManager.Models
{
    public sealed class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public sealed class LoginResponse
    {
        public string Token { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; }
    }

    public sealed class DashboardSummaryDto
    {
        public int ProductCount { get; set; }
        public int LowStockCount { get; set; }
        public decimal TotalInToday { get; set; }
        public decimal TotalOutToday { get; set; }
        public List<StockMovementDto> RecentMovements { get; set; }
    }

    public sealed class ProductDto
    {
        public int ProductId { get; set; }
        public string InternalCode { get; set; }
        public string ProductName { get; set; }
        public string ProductCode { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public decimal CurrentQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal MinimumStock { get; set; }
        public int? UnitId { get; set; }
        public string UnitName { get; set; }
        public string Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsLowStock { get; set; }
        public byte[] RowVersion { get; set; }
    }

public class CreateProductRequest
    {
        public string InternalCode { get; set; }
        public string ProductName { get; set; }
        public string ProductCode { get; set; }
        public int CategoryId { get; set; }
        public decimal CurrentQuantity { get; set; }
        public decimal PurchasePrice { get; set; }
        public decimal SalePrice { get; set; }
        public decimal MinimumStock { get; set; }
        public int? UnitId { get; set; }
        public string Notes { get; set; }
        public DateTime? CreatedAtOverride { get; set; }
    }

    public sealed class UpdateProductRequest : CreateProductRequest
    {
        public int ProductId { get; set; }
    }

    public sealed class ProductFilterRequest
    {
        public string Name { get; set; }
        public string ProductCode { get; set; }
        public int? CategoryId { get; set; }
        public bool? LowStockOnly { get; set; }
    }

    public sealed class StockMovementRequest
    {
        public int ProductId { get; set; }
        public string MovementType { get; set; }
        public decimal Quantity { get; set; }
        public DateTime? MovementDate { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }

        public string Supplier { get; set; }   // حقل المورد الجديد

        public string Notes { get; set; }
    }
    public sealed class MovementDecisionRequest
    {
        public int MovementId { get; set; }
        public string Notes { get; set; }
        public string RejectionReason { get; set; }
    }

    public sealed class MovementFilterRequest
    {
        public int? ProductId { get; set; }
        public string ProductName { get; set; }
        public string ProductCode { get; set; }
        public int? CategoryId { get; set; }
        public string MovementType { get; set; }
        public string Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public string Supplier { get; set; }   // فلتر البحث بالمورد
    }

    public sealed class StockMovementDto
    {
        public int MovementId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public string ProductCode { get; set; }

        // حقل الكود الداخلي للمنتج
        public string InternalCode { get; set; }

        // حقل الـ RGE المستخرج من ProductCode
        public string Rge { get; set; }

        public string MovementType { get; set; }
        public decimal Quantity { get; set; }
        public DateTime MovementDate { get; set; }
        public string DocumentType { get; set; }
        public string DocumentNumber { get; set; }

        public string Supplier { get; set; }   // حقل المورد الجديد للعرض

        public string Status { get; set; }
        public string Username { get; set; }
        public string CreatedBy { get; set; }
        public string ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string RejectionReason { get; set; }
        public string Notes { get; set; }
    }
    public sealed class UserDto
    {
        public int UserId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public sealed class CreateUserRequest
    {
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Password { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class LookupItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public sealed class BackupRequest
    {
        public string BackupFileName { get; set; }
    }

    public sealed class RestoreRequest
    {
        public string BackupFullPath { get; set; }
    }
}
