using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TechZone.Data;

namespace TechZone.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CustomerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            // Customer Name
            ViewBag.CustomerName = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? "Valued Customer";

            // Total Orders
            ViewBag.TotalOrders = await _context.Orders
                .CountAsync(o => o.UserId == userId);

            // Pending Orders
            ViewBag.PendingOrders = await _context.Orders
                .CountAsync(o => o.UserId == userId &&
                                 o.OrderStatus == "Pending");

            // Delivered Orders
            ViewBag.DeliveredOrders = await _context.Orders
                .CountAsync(o => o.UserId == userId &&
                                 o.OrderStatus == "Delivered");

            // Cart Items
            ViewBag.CartItems = await _context.Carts
                .Where(c => c.UserId == userId)
                .SelectMany(c => c.CartItems)
                .SumAsync(ci => (int?)ci.Quantity) ?? 0;

            return View("~/Views/Customer/Dashboard.cshtml");
        }
    }
}