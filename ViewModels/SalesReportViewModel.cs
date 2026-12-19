namespace TechZone.ViewModels
{
    public class SalesReportViewModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal YearlyRevenue { get; set; }

        public int TotalOrders { get; set; }
        public int DeliveredOrders { get; set; }
        public int PendingOrders { get; set; }

        public List<DailySalesViewModel> DailySales { get; set; }
            = new();

        public List<MonthlySalesViewModel> MonthlySales { get; set; }
            = new();

        public List<BestSellingProductViewModel> BestSellingProducts { get; set; }
            = new();
    }

    public class DailySalesViewModel
    {
        public DateTime Date { get; set; }
        public decimal Revenue { get; set; }
    }

    public class MonthlySalesViewModel
    {
        public string Month { get; set; } = string.Empty;
        public decimal Revenue { get; set; }
    }

    public class BestSellingProductViewModel
    {
        public string ProductName { get; set; } = string.Empty;
        public int TotalQuantity { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}