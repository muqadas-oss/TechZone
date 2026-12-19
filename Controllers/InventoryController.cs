using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TechZone.Data;
using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    [Authorize(Roles = "Admin")]
    public class InventoryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public InventoryController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Inventory Management
        public async Task<IActionResult> Index(
            string? search,
            string? stockStatus)
        {
            var query = _context.Products
                .Include(p => p.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search));
            }

            if (stockStatus == "Low")
            {
                query = query.Where(p =>
                    p.StockQuantity > 0 &&
                    p.StockQuantity <= 5);
            }
            else if (stockStatus == "Out")
            {
                query = query.Where(p =>
                    p.StockQuantity == 0);
            }
            else if (stockStatus == "Available")
            {
                query = query.Where(p =>
                    p.StockQuantity > 5);
            }

            ViewBag.Search = search;
            ViewBag.StockStatus = stockStatus;

            return View(await query
                .OrderBy(p => p.StockQuantity)
                .ToListAsync());
        }

        // Update Product Stock
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStock(
            int id,
            int quantity)
        {
            if (quantity < 0 || quantity > 100000)
            {
                TempData["Error"] =
                    "Please enter a valid stock quantity.";

                return RedirectToAction(nameof(Index));
            }

            var product = await _context.Products.FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            int oldStock = product.StockQuantity;
            int difference = quantity - oldStock;

            if (difference != 0)
            {
                int soldStock = Math.Max(
                    0,
                    product.InitialStock - oldStock);

                product.StockQuantity = quantity;

                product.InitialStock = soldStock + quantity;

                product.UpdatedAt = DateTime.UtcNow;

                var userId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                var transaction = new InventoryTransaction
                {
                    ProductId = product.Id,
                    TransactionType = "Adjustment",
                    Quantity = Math.Abs(difference),
                    Notes = difference > 0
                        ? $"Stock increased from {oldStock} to {quantity}"
                        : $"Stock decreased from {oldStock} to {quantity}",
                    PerformedByUserId = userId
                };

                _context.InventoryTransactions.Add(transaction);

                await _context.SaveChangesAsync();
            }

            TempData["Success"] =
                "Product stock updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // Inventory Report
        public async Task<IActionResult> Report()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .OrderBy(p => p.Name)
                .ToListAsync();

            var report = new InventoryReportViewModel
            {
                TotalProducts = products.Count,

                AvailableProducts = products.Count(
                    p => p.StockQuantity > 5),

                LowStockProducts = products.Count(
                    p => p.StockQuantity > 0 &&
                         p.StockQuantity <= 5),

                OutOfStockProducts = products.Count(
                    p => p.StockQuantity == 0),

                TotalStockQuantity = products.Sum(
                    p => p.StockQuantity),

                // Stock value is calculated using selling price.
                TotalInventoryValue = products.Sum(
                    p => p.Price * p.StockQuantity),

                Products = products.Select(p =>
                    new ProductStockReportViewModel
                    {
                        Id = p.Id,

                        ProductName = p.Name,

                        CategoryName = p.Category != null
                            ? p.Category.Name
                            : "Uncategorized",

                        StockQuantity = p.StockQuantity,

                        Price = p.Price,

                        StockValue = p.Price * p.StockQuantity,

                        StockStatus = p.StockQuantity == 0
                            ? "Out of Stock"
                            : p.StockQuantity <= 5
                                ? "Low Stock"
                                : "Available"
                    }).ToList()
            };

            return View(report);
        }
    }
}