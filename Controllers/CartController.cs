using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TechZone.Data;
using TechZone.Models;

namespace TechZone.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // View Shopping Cart
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            return View(cart);
        }

        // Add Product to Cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(
            int productId, int quantity = 1)
        {
            if (quantity < 1)
            {
                TempData["Error"] =
                    "Please enter a valid quantity.";

                return RedirectToAction("Details", "Products",
                    new { id = productId });
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(p =>
                    p.Id == productId && p.IsActive);

            if (product == null)
                return NotFound();

            if (product.StockQuantity <= 0)
            {
                TempData["Error"] =
                    "This product is currently out of stock.";

                return RedirectToAction("Details", "Products",
                    new { id = productId });
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var cart = await _context.Carts
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart
                {
                    UserId = userId
                };

                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(i =>
                    i.CartId == cart.Id &&
                    i.ProductId == productId);

            int currentQuantity = existingItem?.Quantity ?? 0;

            int remainingStock =
                product.StockQuantity - currentQuantity;

            if (quantity > remainingStock)
            {
                TempData["Error"] =
                    $"Only {Math.Max(0, remainingStock)} more item(s) can be added. Available stock is {product.StockQuantity}.";

                return RedirectToAction("Details", "Products",
                    new { id = productId });
            }

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
                existingItem.UnitPrice = product.Price;
            }
            else
            {
                _context.CartItems.Add(new CartItem
                {
                    CartId = cart.Id,
                    ProductId = product.Id,
                    Quantity = quantity,
                    UnitPrice = product.Price
                });
            }

            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Product added to your cart successfully!";

            return RedirectToAction("Index");
        }

        // Remove Product from Cart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var item = await _context.CartItems
                .Include(i => i.Cart)
                .FirstOrDefaultAsync(i =>
                    i.Id == id && i.Cart!.UserId == userId);

            if (item == null)
                return NotFound();

            _context.CartItems.Remove(item);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Product removed from cart.";

            return RedirectToAction("Index");
        }

        // Update Cart Quantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(
            int id, int quantity)
        {
            if (quantity < 1)
            {
                TempData["Error"] =
                    "Quantity must be at least 1.";

                return RedirectToAction("Index");
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var item = await _context.CartItems
                .Include(i => i.Cart)
                .Include(i => i.Product)
                .FirstOrDefaultAsync(i =>
                    i.Id == id && i.Cart!.UserId == userId);

            if (item == null)
                return NotFound();

            if (item.Product == null ||
                !item.Product.IsActive)
            {
                TempData["Error"] =
                    "This product is no longer available.";

                return RedirectToAction("Index");
            }

            if (item.Product.StockQuantity <= 0 ||
                quantity > item.Product.StockQuantity)
            {
                TempData["Error"] =
                    $"Only {item.Product.StockQuantity} item(s) are currently available.";

                return RedirectToAction("Index");
            }

            item.Quantity = quantity;
            item.UnitPrice = item.Product.Price;
            item.Cart!.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Cart updated successfully!";

            return RedirectToAction("Index");
        }
    }
}