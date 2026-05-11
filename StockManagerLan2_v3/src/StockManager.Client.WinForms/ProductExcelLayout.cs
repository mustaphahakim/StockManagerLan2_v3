using StockManager.Models;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace StockManager.Client.WinForms
{
    internal sealed class ProductExcelMetadata
    {
        public string VisibleNotes { get; set; }
        public string SupplierName { get; set; }
        public string RowNumberDisplay { get; set; }
        public string CategoryDisplay { get; set; }
        public string ProductCodeDisplay { get; set; }
        public string InternalCodeDisplay { get; set; }
        public string PriceDisplay { get; set; }
        public string QuantityDisplay { get; set; }
        public string TotalDisplay { get; set; }
        public string DateDisplay { get; set; }
        public string StockClassificationOverride { get; set; }
    }

    internal static class ProductExcelLayout
    {
        public const string HeaderRowNumber = "الرقم";
        public const string HeaderCategory = "الفئة";
        public const string HeaderProductName = "اسم المادة";
        public const string HeaderProductCode = "رقم RGE/رقم البطاقة";
        public const string HeaderInternalCode = "رقم الجرد";
        public const string HeaderPrice = "السعر";
        public const string HeaderQuantity = "الكمية";
        public const string HeaderTotal = "الإجمالي";
        public const string HeaderSupplier = "المورد";
        public const string HeaderDate = "التاريخ";

        private const string SupplierLinePrefix = "[IMPORT_SUPPLIER]";
        private const string RowNumberLinePrefix = "[IMPORT_ROW_NUMBER]";
        private const string CategoryLinePrefix = "[IMPORT_CATEGORY]";
        private const string ProductCodeLinePrefix = "[IMPORT_PRODUCT_CODE]";
        private const string InternalCodeLinePrefix = "[IMPORT_INTERNAL_CODE]";
        private const string PriceLinePrefix = "[IMPORT_PRICE]";
        private const string QuantityLinePrefix = "[IMPORT_QUANTITY]";
        private const string TotalLinePrefix = "[IMPORT_TOTAL]";
        private const string DateLinePrefix = "[IMPORT_DATE]";
        private const string StockClassLinePrefix = "[STOCK_CLASS]";

        public static readonly string[] ExactHeaders =
        {
            HeaderRowNumber,
            HeaderCategory,
            HeaderProductName,
            HeaderProductCode,
            HeaderInternalCode,
            HeaderPrice,
            HeaderQuantity,
            HeaderTotal,
            HeaderSupplier,
            HeaderDate
        };

        public static ProductExcelMetadata ParseNotes(string notes)
        {
            var metadata = new ProductExcelMetadata
            {
                VisibleNotes = string.Empty,
                SupplierName = null,
                RowNumberDisplay = null,
                CategoryDisplay = null,
                ProductCodeDisplay = null,
                InternalCodeDisplay = null,
                PriceDisplay = null,
                QuantityDisplay = null,
                TotalDisplay = null,
                DateDisplay = null,
                StockClassificationOverride = null
            };

            if (string.IsNullOrWhiteSpace(notes))
            {
                return metadata;
            }

            var visibleLines = new List<string>();
            var lines = notes
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var rawLine in lines)
            {
                var line = (rawLine ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                if (line.StartsWith(SupplierLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.SupplierName = ExtractMetadataValue(line, SupplierLinePrefix);
                    continue;
                }

                if (line.StartsWith(RowNumberLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.RowNumberDisplay = ExtractMetadataValue(line, RowNumberLinePrefix);
                    continue;
                }

                if (line.StartsWith(CategoryLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.CategoryDisplay = ExtractMetadataValue(line, CategoryLinePrefix);
                    continue;
                }

                if (line.StartsWith(ProductCodeLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.ProductCodeDisplay = ExtractMetadataValue(line, ProductCodeLinePrefix);
                    continue;
                }

                if (line.StartsWith(InternalCodeLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.InternalCodeDisplay = ExtractMetadataValue(line, InternalCodeLinePrefix);
                    continue;
                }

                if (line.StartsWith(PriceLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.PriceDisplay = ExtractMetadataValue(line, PriceLinePrefix);
                    continue;
                }

                if (line.StartsWith(QuantityLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.QuantityDisplay = ExtractMetadataValue(line, QuantityLinePrefix);
                    continue;
                }

                if (line.StartsWith(TotalLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.TotalDisplay = ExtractMetadataValue(line, TotalLinePrefix);
                    continue;
                }

                if (line.StartsWith(DateLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.DateDisplay = ExtractMetadataValue(line, DateLinePrefix);
                    continue;
                }

                if (line.StartsWith(StockClassLinePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    metadata.StockClassificationOverride = ExtractMetadataValue(line, StockClassLinePrefix);
                    continue;
                }

                visibleLines.Add(line);
            }

            metadata.VisibleNotes = string.Join(Environment.NewLine, visibleLines.ToArray());
            return metadata;
        }

        public static string BuildNotes(string visibleNotes, string supplierName)
        {
            return BuildNotes(
                visibleNotes,
                new ProductExcelMetadata
                {
                    SupplierName = supplierName
                });
        }

        public static string BuildNotes(string visibleNotes, ProductExcelMetadata metadata)
        {
            var lines = new List<string>();
            var cleanedNotes = (visibleNotes ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(cleanedNotes))
            {
                lines.Add(cleanedNotes);
            }

            if (metadata != null)
            {
                AddMetadataLine(lines, SupplierLinePrefix, metadata.SupplierName);
                AddMetadataLine(lines, RowNumberLinePrefix, metadata.RowNumberDisplay);
                AddMetadataLine(lines, CategoryLinePrefix, metadata.CategoryDisplay);
                AddMetadataLine(lines, ProductCodeLinePrefix, metadata.ProductCodeDisplay);
                AddMetadataLine(lines, InternalCodeLinePrefix, metadata.InternalCodeDisplay);
                AddMetadataLine(lines, PriceLinePrefix, metadata.PriceDisplay);
                AddMetadataLine(lines, QuantityLinePrefix, metadata.QuantityDisplay);
                AddMetadataLine(lines, TotalLinePrefix, metadata.TotalDisplay);
                AddMetadataLine(lines, DateLinePrefix, metadata.DateDisplay);
                AddMetadataLine(lines, StockClassLinePrefix, metadata.StockClassificationOverride);
            }

            return string.Join(Environment.NewLine, lines.ToArray());
        }

        public static string GetSupplierName(ProductDto product)
        {
            return ParseNotes(product == null ? null : product.Notes).SupplierName;
        }

        public static string GetRowNumberDisplay(ProductDto product)
        {
            return ParseNotes(product == null ? null : product.Notes).RowNumberDisplay;
        }

        public static int? GetRowNumberSortValue(ProductDto product)
        {
            var display = GetRowNumberDisplay(product);
            if (string.IsNullOrWhiteSpace(display))
            {
                return null;
            }

            int value;
            return int.TryParse(display.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
                ? (int?)value
                : null;
        }

        public static string GetCategoryDisplay(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            return metadata.CategoryDisplay ?? (product == null ? string.Empty : product.CategoryName ?? string.Empty);
        }

        public static string GetProductCodeDisplay(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            return metadata.ProductCodeDisplay ?? (product == null ? string.Empty : product.ProductCode ?? string.Empty);
        }

        public static string GetInternalCodeDisplay(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            return metadata.InternalCodeDisplay ?? (product == null ? string.Empty : product.InternalCode ?? string.Empty);
        }

        public static string GetPriceDisplay(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            return metadata.PriceDisplay ?? FormatNumber(product == null ? 0m : product.PurchasePrice);
        }

        public static string GetQuantityDisplay(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            return metadata.QuantityDisplay ?? FormatNumber(product == null ? 0m : product.CurrentQuantity);
        }

        public static string GetTotalDisplay(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            return metadata.TotalDisplay ?? FormatNumber(product == null ? 0m : product.PurchasePrice * product.CurrentQuantity);
        }

        public static string GetDisplayDate(ProductDto product)
        {
            var metadata = ParseNotes(product == null ? null : product.Notes);
            if (metadata.DateDisplay != null)
            {
                return metadata.DateDisplay;
            }

            if (product == null || product.CreatedAt == DateTime.MinValue)
            {
                return string.Empty;
            }

            return product.CreatedAt.ToString("dd/MM/yyyy", CultureInfo.CurrentCulture);
        }

        public static string GetStockClassificationOverride(ProductDto product)
        {
            return ParseNotes(product == null ? null : product.Notes).StockClassificationOverride;
        }

        public static string NormalizeStockClassification(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var normalized = value.Trim();
            if (string.Equals(normalized, "Alive", StringComparison.OrdinalIgnoreCase) || string.Equals(normalized, "مخزون حي", StringComparison.CurrentCultureIgnoreCase))
            {
                return "Alive";
            }

            if (string.Equals(normalized, "Dormant", StringComparison.OrdinalIgnoreCase) || string.Equals(normalized, "مخزون نائم", StringComparison.CurrentCultureIgnoreCase))
            {
                return "Dormant";
            }

            if (string.Equals(normalized, "Dead", StringComparison.OrdinalIgnoreCase) || string.Equals(normalized, "مخزون ميت", StringComparison.CurrentCultureIgnoreCase))
            {
                return "Dead";
            }

            return null;
        }

        public static string ToStockClassificationDisplay(string value)
        {
            var normalized = NormalizeStockClassification(value);
            if (string.Equals(normalized, "Alive", StringComparison.Ordinal))
            {
                return "مخزون حي";
            }

            if (string.Equals(normalized, "Dormant", StringComparison.Ordinal))
            {
                return "مخزون نائم";
            }

            if (string.Equals(normalized, "Dead", StringComparison.Ordinal))
            {
                return "مخزون ميت";
            }

            return string.Empty;
        }

        public static string FormatNumber(decimal value)
        {
            return value.ToString("N2", CultureInfo.CurrentCulture);
        }

        private static string ExtractMetadataValue(string line, string prefix)
        {
            var value = line.Substring(prefix.Length);
            return value.StartsWith(" ", StringComparison.Ordinal) ? value.Substring(1) : value;
        }

        private static void AddMetadataLine(ICollection<string> lines, string prefix, string value)
        {
            if (value == null)
            {
                return;
            }

            lines.Add(prefix + " " + value);
        }
    }
}
