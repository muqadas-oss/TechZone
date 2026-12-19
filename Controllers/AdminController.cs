using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Admin Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var model = new DashboardViewModel
            {
                TotalProducts = await _context.Products.CountAsync(),

                TotalCategories = await _context.Categories.CountAsync(),

                TotalCustomers = await _context.Users.CountAsync(),

                TotalOrders = await _context.Orders.CountAsync(),

                PendingOrders = await _context.Orders
                    .CountAsync(o => o.OrderStatus == "Pending"),

                CompletedOrders = await _context.Orders
                    .CountAsync(o => o.OrderStatus == "Delivered"),

                LowStockProducts = await _context.Products
                    .CountAsync(p => p.IsActive && p.StockQuantity <= 5),

                TotalRevenue = await _context.Payments
                    .Where(p => p.PaymentStatus == "Paid")
                    .SumAsync(p => (decimal?)p.Amount) ?? 0,

                RecentOrders = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.OrderItems)
                        .ThenInclude(i => i.Product)
                    .OrderByDescending(o => o.OrderDate)
                    .Take(8)
                    .Select(o => new RecentOrderViewModel
                    {
                        Id = o.Id,
                        OrderNumber = o.OrderNumber,

                        CustomerName = o.User != null
                            ? o.User.FullName
                            : "Unknown Customer",

                        TotalAmount = o.SubTotal + o.ShippingCost,
                        Status = o.OrderStatus,
                        OrderDate = o.OrderDate,

                        Items = o.OrderItems.Select(i =>
                            new RecentOrderItemViewModel
                            {
                                ProductName = i.ProductName,

                                ProductImage = !string.IsNullOrEmpty(i.ProductImage)
                                    ? i.ProductImage
                                    : (i.Product != null
                                        ? i.Product.ImageUrl
                                        : ""),

                                Quantity = i.Quantity,
                                UnitPrice = i.UnitPrice
                            }).ToList()
                    })
                    .ToListAsync()
            };

            return View(model);
        }

        // Admin Sales Report
        public async Task<IActionResult> SalesReport()
        {
            // Pakistan local date (UTC + 5)
            var pakistanNow = DateTime.UtcNow.AddHours(5);

            var today = pakistanNow.Date;
            var monthStart = new DateTime(
                pakistanNow.Year,
                pakistanNow.Month,
                1);

            var yearStart = new DateTime(
                pakistanNow.Year,
                1,
                1);

            // Convert Pakistan date boundaries to UTC
            var todayUtc = today.AddHours(-5);
            var monthStartUtc = monthStart.AddHours(-5);
            var yearStartUtc = yearStart.AddHours(-5);

            var nextDayUtc = today.AddDays(1).AddHours(-5);

            var payments = await _context.Payments
                .Where(p => p.PaymentStatus == "Paid")
                .Select(p => new
                {
                    p.OrderId,
                    p.Amount,
                    PaidDate = p.PaidAt ?? p.PaymentDate
                })
                .ToListAsync();

            var model = new SalesReportViewModel();

            model.TotalRevenue = payments.Sum(p => p.Amount);

            model.TodayRevenue = payments
                .Where(p => p.PaidDate >= todayUtc &&
                            p.PaidDate < nextDayUtc)
                .Sum(p => p.Amount);

            model.MonthlyRevenue = payments
                .Where(p => p.PaidDate >= monthStartUtc)
                .Sum(p => p.Amount);

            model.YearlyRevenue = payments
                .Where(p => p.PaidDate >= yearStartUtc)
                .Sum(p => p.Amount);

            model.TotalOrders = await _context.Orders.CountAsync();

            model.DeliveredOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == "Delivered");

            model.PendingOrders = await _context.Orders
                .CountAsync(o => o.OrderStatus == "Pending");

            // Daily sales: last 7 days
            var sevenDaysAgo = today.AddDays(-6).AddHours(-5);

            var recentPayments = payments
                .Where(p => p.PaidDate >= sevenDaysAgo &&
                            p.PaidDate < nextDayUtc)
                .ToList();

            model.DailySales = Enumerable.Range(0, 7)
                .Select(i =>
                {
                    var date = today.AddDays(-6 + i);

                    var startUtc = date.AddHours(-5);
                    var endUtc = date.AddDays(1).AddHours(-5);

                    return new DailySalesViewModel
                    {
                        Date = date,

                        Revenue = recentPayments
                            .Where(p => p.PaidDate >= startUtc &&
                                        p.PaidDate < endUtc)
                            .Sum(p => p.Amount)
                    };
                })
                .ToList();

            // Monthly sales: current year
            model.MonthlySales = Enumerable.Range(1, 12)
                .Select(month =>
                {
                    var start = new DateTime(
                        pakistanNow.Year,
                        month,
                        1);

                    var end = start.AddMonths(1);

                    return new MonthlySalesViewModel
                    {
                        Month = start.ToString("MMM"),

                        Revenue = payments
                            .Where(p =>
                                p.PaidDate >= start.AddHours(-5) &&
                                p.PaidDate < end.AddHours(-5))
                            .Sum(p => p.Amount)
                    };
                })
                .ToList();

            // Best-selling products from paid orders
            var paidOrderIds = payments
                .Select(p => p.OrderId)
                .Distinct()
                .ToList();

            model.BestSellingProducts = await _context.OrderItems
                .Where(i => paidOrderIds.Contains(i.OrderId))
                .GroupBy(i => i.ProductName)
                .Select(g => new BestSellingProductViewModel
                {
                    ProductName = g.Key,
                    TotalQuantity = g.Sum(i => i.Quantity),
                    TotalRevenue = g.Sum(i => i.Quantity * i.UnitPrice)
                })
                .OrderByDescending(p => p.TotalQuantity)
                .Take(10)
                .ToListAsync();

            return View(model);
        }
    }
}