namespace TechZone.ViewModels
{
    public class InventoryReportViewModel
    {
        public int TotalProducts { get; set; }

        public int AvailableProducts { get; set; }

        public int LowStockProducts { get; set; }

        public int OutOfStockProducts { get; set; }

        public int TotalStockQuantity { get; set; }

        public decimal TotalInventoryValue { get; set; }

        public List<ProductStockReportViewModel> Products { get; set; }
            = new();
    }

    public class ProductStockReportViewModel
    {
        public int Id { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public int StockQuantity { get; set; }

        public decimal Price { get; set; }

        public decimal StockValue { get; set; }

        public string StockStatus { get; set; } = string.Empty;
    }
}