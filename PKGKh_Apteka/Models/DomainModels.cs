using System;

namespace PKGKh_Apteka.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Login { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Role { get; set; } = "Pharmacist";
        public bool IsManager => Role == "Manager";
    }

    public class MedicineInfo
    {
        public int Id { get; set; }
        public string Article { get; set; } = string.Empty;
        public string TradeName { get; set; } = string.Empty;
        public string InnName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string DosageForm { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public bool RequiresPrescription { get; set; }
        public DateTime ExpiryDate { get; set; }
        public string PrescriptionText => RequiresPrescription ? "По рецепту" : "Без рецепта";
    }

    public class SaleRecord
    {
        public int Id { get; set; }
        public string ReceiptCode { get; set; } = string.Empty;
        public string TradeName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string DiscountType { get; set; } = "None";
        public decimal TotalCost { get; set; }
        public string Status { get; set; } = "Completed";
        public DateTime SaleDate { get; set; }
        public string PharmacistName { get; set; } = string.Empty;
    }

    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}
