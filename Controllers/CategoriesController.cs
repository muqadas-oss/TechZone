using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Models;
using TechZone.Services;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    public class CategoriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ImageService _imageService;

        public CategoriesController(
            ApplicationDbContext context,
            ImageService imageService)
        {
            _context = context;
            _imageService = imageService;
        }

        // PUBLIC CATEGORIES PAGE
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View("Index", categories);
        }

        // ADMIN MANAGE CATEGORIES
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Manage()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Include(c => c.Products)
                .OrderBy(c => c.Name)
                .ToListAsync();

            return View("Manage", categories);
        }

        // CREATE GET
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryViewModel());
        }

        // CREATE POST
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryViewModel model)
        {
            if (await _context.Categories.AnyAsync(c =>
                c.Name.ToLower() == model.Name.Trim().ToLower()))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This category already exists.");
            }

            if (!ModelState.IsValid)
                return View(model);

            string? imageUrl = null;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                try
                {
                    imageUrl = await _imageService.SaveImageAsync(
                        model.ImageFile, "categories");
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(
                        nameof(model.ImageFile), ex.Message);
                    return View(model);
                }
            }

            var category = new Category
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                ImageUrl = imageUrl,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Category created successfully.";

            return RedirectToAction(nameof(Manage));
        }

        // EDIT GET
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
                return NotFound();

            var model = new CategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                ExistingImageUrl = category.ImageUrl,
                IsActive = category.IsActive
            };

            return View(model);
        }

        // EDIT POST
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, CategoryViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            var category = await _context.Categories.FindAsync(id);

            if (category == null)
                return NotFound();

            if (await _context.Categories.AnyAsync(c =>
                c.Id != id &&
                c.Name.ToLower() == model.Name.Trim().ToLower()))
            {
                ModelState.AddModelError(
                    nameof(model.Name),
                    "This category name is already in use.");
            }

            if (!ModelState.IsValid)
            {
                model.ExistingImageUrl = category.ImageUrl;
                return View(model);
            }

            string? newImageUrl = null;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                try
                {
                    newImageUrl = await _imageService.SaveImageAsync(
                        model.ImageFile, "categories");
                }
                catch (ArgumentException ex)
                {
                    ModelState.AddModelError(
                        nameof(model.ImageFile), ex.Message);
                    model.ExistingImageUrl = category.ImageUrl;
                    return View(model);
                }
            }

            category.Name = model.Name.Trim();
            category.Description = model.Description?.Trim();
            category.IsActive = model.IsActive;

            if (newImageUrl != null)
            {
                var oldImageUrl = category.ImageUrl;
                category.ImageUrl = newImageUrl;
                _imageService.DeleteImage(oldImageUrl);
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Category updated successfully.";

            return RedirectToAction(nameof(Manage));
        }

        // DELETE GET
        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
                return NotFound();

            return View(category);
        }

        // DELETE POST
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var category = await _context.Categories
                .Include(c => c.Products)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
                return NotFound();

            if (category.Products.Any())
            {
                category.IsActive = false;
                TempData["Success"] =
                    "Category was deactivated because it contains products.";
            }
            else
            {
                _context.Categories.Remove(category);
                _imageService.DeleteImage(category.ImageUrl);
                TempData["Success"] = "Category deleted successfully.";
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Manage));
        }
    }
}