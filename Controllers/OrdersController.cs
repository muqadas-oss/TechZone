using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using TechZone.Data;
using TechZone.Models;

namespace TechZone.Controllers
{
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? status)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .Include(o => o.Payment)
                .OrderByDescending(o => o.OrderDate)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(o => o.OrderStatus == status);
            }

            ViewBag.SelectedStatus = status;

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Address)
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .Include(o => o.Payment)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var allowedStatuses = new[]
            {
            "Processing",
            "Shipped",
            "Delivered",
            "Cancelled"
        };

            if (string.IsNullOrWhiteSpace(status) ||
                !allowedStatuses.Contains(status))
            {
                TempData["Error"] = "Invalid order status.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (status == "Cancelled")
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable);

                try
                {
                    var order = await _context.Orders
                        .Include(o => o.OrderItems)
                            .ThenInclude(i => i.Product)
                        .FirstOrDefaultAsync(o => o.Id == id);

                    if (order == null)
                    {
                        await transaction.RollbackAsync();
                        return NotFound();
                    }

                    if (order.OrderStatus == "Delivered" ||
                        order.OrderStatus == "Cancelled")
                    {
                        await transaction.RollbackAsync();

                        TempData["Error"] =
                            "This order can no longer be updated.";

                        return RedirectToAction(nameof(Details), new { id });
                    }

                    var userId = User.FindFirstValue(
                        ClaimTypes.NameIdentifier);

                    if (order.OrderItems.Any(i => i.Product == null))
                    {
                        await transaction.RollbackAsync();

                        TempData["Error"] =
                            "A product linked to this order could not be found.";

                        return RedirectToAction(nameof(Details), new { id });
                    }

                    foreach (var item in order.OrderItems)
                    {
                        var product = item.Product!;

                        product.StockQuantity += item.Quantity;
                        product.UpdatedAt = DateTime.UtcNow;

                        _context.InventoryTransactions.Add(
                            new InventoryTransaction
                            {
                                ProductId = product.Id,
                                TransactionType = "Cancellation",
                                Quantity = item.Quantity,
                                Notes = $"Stock restored from cancelled order {order.OrderNumber}",
                                PerformedByUserId = userId
                            });
                    }

                    order.OrderStatus = "Cancelled";

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] =
                        "Order cancelled successfully and product stock restored.";

                    return RedirectToAction(nameof(Details), new { id });
                }
                catch
                {
                    await transaction.RollbackAsync();

                    TempData["Error"] =
                        "Order cancellation failed. No stock changes were saved.";

                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            var existingOrder = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == id);

            if (existingOrder == null)
            {
                return NotFound();
            }

            if (existingOrder.OrderStatus == "Delivered" ||
                existingOrder.OrderStatus == "Cancelled")
            {
                TempData["Error"] =
                    "This order can no longer be updated.";

                return RedirectToAction(nameof(Details), new { id });
            }

            existingOrder.OrderStatus = status;

            if (status == "Delivered")
            {
                existingOrder.DeliveredAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                status == "Processing"
                ? "Order approved successfully!"
                : status == "Shipped"
                ? "Order shipped successfully!"
                : "Order status updated successfully!";

            return RedirectToAction(nameof(Details), new { id });
        }

        // Mark Cash on Delivery payment as received
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkPaymentAsPaid(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Payment)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.OrderStatus != "Delivered")
            {
                TempData["Error"] =
                    "Payment can only be marked as paid after delivery.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (order.Payment == null)
            {
                TempData["Error"] =
                    "Payment record was not found for this order.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (!string.Equals(
                order.Payment.PaymentMethod,
                "Cash on Delivery",
                StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] =
                    "This action is only available for Cash on Delivery.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (order.Payment.PaymentStatus == "Paid")
            {
                TempData["Error"] =
                    "This payment is already marked as paid.";

                return RedirectToAction(nameof(Details), new { id });
            }

            order.Payment.PaymentStatus = "Paid";
            order.Payment.PaidAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Payment marked as Paid successfully!";

            return RedirectToAction(nameof(Details), new { id });
        }
    }

}