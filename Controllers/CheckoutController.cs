using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using TechZone.Data;
using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CheckoutController(ApplicationDbContext context)
        {
            _context = context;
        }

        private async Task LoadSavedAddresses(
            CheckoutViewModel model, string userId)
        {
            var addresses = await _context.Addresses
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            model.SavedAddresses = addresses.Select(a =>
                new SelectListItem
                {
                    Value = a.Id.ToString(),
                    Text = $"{a.FullName} - {a.StreetAddress}, {a.City}",
                    Selected = model.SelectedAddressId == a.Id
                }).ToList();
        }

        // GET: Checkout
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                TempData["Error"] = "Your shopping cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            var user = await _context.Users.FindAsync(userId);

            var defaultAddress = await _context.Addresses
                .FirstOrDefaultAsync(a =>
                    a.UserId == userId && a.IsDefault);

            var model = new CheckoutViewModel
            {
                FullName = defaultAddress?.FullName
                    ?? user?.FullName ?? "",

                PhoneNumber = defaultAddress?.PhoneNumber
                    ?? user?.PhoneNumber ?? "",

                StreetAddress = defaultAddress?.StreetAddress
                    ?? user?.Address ?? "",

                City = defaultAddress?.City
                    ?? user?.City ?? "",

                State = defaultAddress?.State ?? "",

                PostalCode = defaultAddress?.PostalCode
                    ?? user?.PostalCode ?? "",

                Country = defaultAddress?.Country ?? "Pakistan",

                SelectedAddressId = defaultAddress?.Id,

                PaymentMethod = "Cash on Delivery"
            };

            await LoadSavedAddresses(model, userId);

            return View(model);
        }

        // POST: Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(
            CheckoutViewModel model)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            if (model.PaymentMethod != "Cash on Delivery")
            {
                ModelState.AddModelError(
                    nameof(model.PaymentMethod),
                    "Only Cash on Delivery is currently available.");
            }

            // If a saved address is selected, load only
            // an address belonging to the current customer.
            if (model.SelectedAddressId.HasValue)
            {
                var savedAddress = await _context.Addresses
                    .FirstOrDefaultAsync(a =>
                        a.Id == model.SelectedAddressId.Value &&
                        a.UserId == userId);

                if (savedAddress == null)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedAddressId),
                        "Selected address is invalid.");

                    await LoadSavedAddresses(model, userId);
                    return View(model);
                }

                model.FullName = savedAddress.FullName;
                model.PhoneNumber = savedAddress.PhoneNumber;
                model.StreetAddress = savedAddress.StreetAddress;
                model.City = savedAddress.City;
                model.State = savedAddress.State;
                model.PostalCode = savedAddress.PostalCode;
                model.Country = savedAddress.Country;
            }

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                TempData["Error"] = "Your shopping cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            if (!ModelState.IsValid)
            {
                await LoadSavedAddresses(model, userId);
                return View(model);
            }

            // Initial stock validation
            foreach (var item in cart.CartItems)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(p => p.Id == item.ProductId);

                if (product == null ||
                    !product.IsActive ||
                    item.Quantity < 1 ||
                    item.Quantity > product.StockQuantity)
                {
                    ModelState.AddModelError(
                        "",
                        "A product is unavailable or its stock has changed. Please update your cart.");

                    await LoadSavedAddresses(model, userId);
                    return View(model);
                }

                item.Product = product;
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                // Recheck stock inside transaction
                foreach (var item in cart.CartItems)
                {
                    var product = await _context.Products
                        .FirstOrDefaultAsync(p => p.Id == item.ProductId);

                    if (product == null ||
                        !product.IsActive ||
                        item.Quantity < 1 ||
                        item.Quantity > product.StockQuantity)
                    {
                        await transaction.RollbackAsync();

                        ModelState.AddModelError(
                            "",
                            "Stock changed during checkout. Please review your cart.");

                        await LoadSavedAddresses(model, userId);
                        return View(model);
                    }

                    item.Product = product;
                }

                decimal subtotal = cart.CartItems.Sum(
                    i => i.Product!.Price * i.Quantity);

                var address = new Address
                {
                    FullName = model.FullName.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    StreetAddress = model.StreetAddress.Trim(),
                    City = model.City.Trim(),
                    State = model.State.Trim(),
                    PostalCode = model.PostalCode.Trim(),
                    Country = model.Country.Trim(),
                    UserId = userId
                };

                var order = new Order
                {
                    OrderNumber = "TZ-" +
                        Guid.NewGuid().ToString("N")[..10].ToUpper(),

                    UserId = userId,
                    Address = address,
                    SubTotal = subtotal,
                    ShippingCost = 0,
                    OrderStatus = "Pending",
                    PaymentStatus = "Pending",
                    Notes = model.Notes,
                    OrderDate = DateTime.UtcNow
                };

                foreach (var item in cart.CartItems)
                {
                    var product = item.Product!;

                    order.OrderItems.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        ProductImage = product.ImageUrl,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price
                    });

                    product.StockQuantity -= item.Quantity;
                    product.UpdatedAt = DateTime.UtcNow;

                    _context.InventoryTransactions.Add(
                        new InventoryTransaction
                        {
                            ProductId = product.Id,
                            TransactionType = "Sale",
                            Quantity = item.Quantity,
                            Notes = "Stock reduced for order " +
                                order.OrderNumber,
                            PerformedByUserId = userId
                        });
                }

                var payment = new Payment
                {
                    Order = order,
                    PaymentMethod = "Cash on Delivery",
                    PaymentStatus = "Pending",
                    Amount = subtotal
                };

                _context.Orders.Add(order);
                _context.Payments.Add(payment);

                _context.CartItems.RemoveRange(cart.CartItems);
                cart.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["OrderNumber"] = order.OrderNumber;

                return RedirectToAction("Confirmation");
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    "Something went wrong while placing your order. Please try again.");

                await LoadSavedAddresses(model, userId);
                return View(model);
            }
        }

        // Order Confirmation
        [HttpGet]
        public IActionResult Confirmation()
        {
            var orderNumber =
                TempData["OrderNumber"] as string;

            if (string.IsNullOrWhiteSpace(orderNumber))
                return RedirectToAction("Index", "Home");

            ViewBag.OrderNumber = orderNumber;

            return View();
        }
    }
}