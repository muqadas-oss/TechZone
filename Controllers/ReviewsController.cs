using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TechZone.Data;
using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Customer: Add Review
        [Authorize(Roles = "Customer")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReviewViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please enter a valid rating and comment.";
                return RedirectToAction("Details", "Products",
                    new { id = model.ProductId });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            // Check whether customer purchased this product
            var hasPurchased = await _context.OrderItems
                .Include(i => i.Order)
                .AnyAsync(i =>
                    i.ProductId == model.ProductId &&
                    i.Order != null &&
                    i.Order.UserId == userId);

            if (!hasPurchased)
            {
                TempData["Error"] =
                    "You can review only products you have purchased.";

                return RedirectToAction("Details", "Products",
                    new { id = model.ProductId });
            }

            // Prevent duplicate reviews
            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r =>
                    r.ProductId == model.ProductId &&
                    r.UserId == userId);

            if (alreadyReviewed)
            {
                TempData["Error"] =
                    "You have already reviewed this product.";

                return RedirectToAction("Details", "Products",
                    new { id = model.ProductId });
            }

            var review = new Review
            {
                ProductId = model.ProductId,
                UserId = userId,
                Rating = model.Rating,
                Comment = model.Comment,
                IsApproved = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your review has been submitted for approval.";

            return RedirectToAction("Details", "Products",
                new { id = model.ProductId });
        }

        // Admin: Manage Reviews
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var reviews = await _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        // Admin: Approve Review
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var review = await _context.Reviews.FindAsync(id);

            if (review == null)
                return NotFound();

            review.IsApproved = true;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Review approved successfully.";

            return RedirectToAction(nameof(Manage));
        }

        // Admin: Delete Review
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.Reviews.FindAsync(id);

            if (review == null)
                return NotFound();

            _context.Reviews.Remove(review);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Review deleted successfully.";

            return RedirectToAction(nameof(Manage));
        }
    }
}