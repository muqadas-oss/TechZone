using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Models;
using TechZone.Services;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ImageService _imageService;

        public ProductsController(
            ApplicationDbContext context,
            ImageService imageService)
        {
            _context = context;
            _imageService = imageService;
        }

        // =====================================
        // PRODUCT INDEX WITH COMPLETE FILTERS
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            string? sort,
            string? categoryName,
            string? brand,
            decimal? minPrice,
            decimal? maxPrice,
            string? availability)
        {
            var products = _context.Products
                .Include(p => p.Category)
                .Where(p => p.IsActive)
                .AsQueryable();

            // Category filtering from Home Page
            if (!string.IsNullOrWhiteSpace(categoryName))
            {
                var categoryKey = categoryName.Trim().ToLower();

                string[] matchingNames = categoryKey switch
                {
                    "smartphones" => new[]
                    {
                        "smartphone", "mobile", "phone"
                    },

                    "laptops" => new[]
                    {
                        "laptop", "notebook"
                    },

                    "headphones" => new[]
                    {
                        "headphone", "headset", "earbud", "earphone"
                    },

                    "smartgadgets" => new[]
                    {
                        "smartwatch", "smart watch",
                        "wearable", "gadget"
                    },

                    _ => new[] { categoryName.Trim() }
                };

                var categories = await _context.Categories
                    .Where(c => c.IsActive)
                    .Select(c => new { c.Id, c.Name })
                    .ToListAsync();

                var matchingIds = categories
                    .Where(c => matchingNames.Any(name =>
                        c.Name.Contains(
                            name,
                            StringComparison.OrdinalIgnoreCase)))
                    .Select(c => c.Id)
                    .ToList();

                products = products.Where(p =>
                    matchingIds.Contains(p.CategoryId));

                ViewBag.CategoryName = categoryName;
            }
            else if (categoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            // Search Filter
            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(p =>
                    p.Name.Contains(search) ||
                    (p.Brand != null && p.Brand.Contains(search)));
            }

            // Brand Filter
            if (!string.IsNullOrWhiteSpace(brand))
            {
                products = products.Where(p =>
                    p.Brand == brand);
            }

            // Minimum Price Filter
            if (minPrice.HasValue)
            {
                products = products.Where(p =>
                    p.Price >= minPrice.Value);
            }

            // Maximum Price Filter
            if (maxPrice.HasValue)
            {
                products = products.Where(p =>
                    p.Price <= maxPrice.Value);
            }

            // Stock Availability Filter
            if (availability == "InStock")
            {
                products = products.Where(p =>
                    p.StockQuantity > 0);
            }
            else if (availability == "OutOfStock")
            {
                products = products.Where(p =>
                    p.StockQuantity <= 0);
            }

            // Sorting
            products = sort switch
            {
                "price-low" => products.OrderBy(p => p.Price),

                "price-high" => products.OrderByDescending(p => p.Price),

                "name" => products.OrderBy(p => p.Name),

                "newest" => products.OrderByDescending(p => p.CreatedAt),

                _ => products.OrderByDescending(p => p.IsFeatured)
                    .ThenByDescending(p => p.CreatedAt)
            };

            // ViewBag Values
            ViewBag.Search = search;
            ViewBag.CategoryId = categoryId;
            ViewBag.Sort = sort;
            ViewBag.Brand = brand;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.Availability = availability;

            // Active Categories
            ViewBag.Categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            // Available Brands
            ViewBag.Brands = await _context.Products
                .Where(p => p.IsActive &&
                            p.Brand != null &&
                            p.Brand != "")
                .Select(p => p.Brand)
                .Distinct()
                .OrderBy(b => b)
                .ToListAsync();

            return View(await products.ToListAsync());
        }

        // =====================================
        // PRODUCT DETAILS
        // =====================================

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p =>
                    p.Id == id && p.IsActive);

            if (product == null)
                return NotFound();

            ViewBag.Reviews = await _context.Reviews
                .Where(r => r.ProductId == id && r.IsApproved)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(product);
        }

        // =====================================
        // ADMIN MANAGE PRODUCTS
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Manage()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(products);
        }

        // =====================================
        // CREATE PRODUCT - GET
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategoriesAsync();
            return View(new ProductViewModel());
        }

        // =====================================
        // CREATE PRODUCT - POST
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel model)
        {
            if (model.ImageFile == null)
            {
                ModelState.AddModelError(
                    nameof(model.ImageFile),
                    "Please select a product image.");
            }

            if (!ModelState.IsValid)
            {
                await LoadCategoriesAsync(model.CategoryId);
                return View(model);
            }

            string imageUrl;

            try
            {
                imageUrl = await _imageService.SaveImageAsync(
                    model.ImageFile!, "products");
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(
                    nameof(model.ImageFile), ex.Message);

                await LoadCategoriesAsync(model.CategoryId);
                return View(model);
            }

            var product = new Product
            {
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                InitialStock = model.StockQuantity,
                StockQuantity = model.StockQuantity,
                Brand = model.Brand?.Trim(),
                CategoryId = model.CategoryId,
                IsFeatured = model.IsFeatured,
                IsActive = model.IsActive,
                ImageUrl = imageUrl,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Product added successfully.";

            return RedirectToAction(nameof(Manage));
        }

        // =====================================
        // EDIT PRODUCT - GET
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            var model = new ProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                StockQuantity = product.StockQuantity,
                Brand = product.Brand,
                CategoryId = product.CategoryId,
                IsFeatured = product.IsFeatured,
                IsActive = product.IsActive,
                ExistingImageUrl = product.ImageUrl
            };

            await LoadCategoriesAsync(model.CategoryId);

            return View(model);
        }

        // =====================================
        // EDIT PRODUCT - POST
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, ProductViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                model.ExistingImageUrl = product.ImageUrl;
                await LoadCategoriesAsync(model.CategoryId);

                return View(model);
            }

            string? newImageUrl = null;

            if (model.ImageFile != null &&
                model.ImageFile.Length > 0)
            {
                try
                {
                    newImageUrl = await _imageService.SaveImageAsync(
                        model.ImageFile, "products");
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(
                        nameof(model.ImageFile), ex.Message);

                    model.ExistingImageUrl = product.ImageUrl;
                    await LoadCategoriesAsync(model.CategoryId);

                    return View(model);
                }
            }

            int oldStock = product.StockQuantity;
            int newStock = model.StockQuantity;

            int soldStock = Math.Max(
                0, product.InitialStock - oldStock);

            product.Name = model.Name.Trim();
            product.Description = model.Description.Trim();
            product.Price = model.Price;
            product.StockQuantity = newStock;
            product.InitialStock = soldStock + newStock;
            product.Brand = model.Brand?.Trim();
            product.CategoryId = model.CategoryId;
            product.IsFeatured = model.IsFeatured;
            product.IsActive = model.IsActive;
            product.UpdatedAt = DateTime.UtcNow;

            if (newImageUrl != null)
            {
                var oldImageUrl = product.ImageUrl;

                product.ImageUrl = newImageUrl;

                _imageService.DeleteImage(oldImageUrl);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Product updated successfully.";

            return RedirectToAction(nameof(Manage));
        }

        // =====================================
        // DELETE PRODUCT - GET
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        // =====================================
        // DELETE PRODUCT - POST
        // =====================================

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            bool isUsedInOrders = await _context.OrderItems
                .AnyAsync(o => o.ProductId == id);

            bool isUsedInCart = await _context.CartItems
                .AnyAsync(c => c.ProductId == id);

            if (isUsedInOrders || isUsedInCart)
            {
                product.IsActive = false;

                TempData["Success"] =
                    "Product was deactivated because it is linked to existing records.";
            }
            else
            {
                _context.Products.Remove(product);

                _imageService.DeleteImage(product.ImageUrl);

                TempData["Success"] =
                    "Product deleted successfully.";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Manage));
        }

        // =====================================
        // LOAD CATEGORIES
        // =====================================

        private async Task LoadCategoriesAsync(
            int? selectedId = null)
        {
            var categories = await _context.Categories
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories,
                "Id",
                "Name",
                selectedId);
        }
    }
}