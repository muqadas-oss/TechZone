using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TechZone.Models;
using TechZone.ViewModels;

namespace TechZone.Controllers
{
    [AllowAnonymous]
    public class SetupController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public SetupController(
            UserManager<AppUser> userManager,
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _configuration = configuration;
            _environment = environment;
        }

        private async Task<bool> CanSetupAsync()
        {
            if (!_environment.IsDevelopment())
                return false;

            if (string.IsNullOrWhiteSpace(
                _configuration["AdminSetup:Secret"]))
                return false;

            var admins = await _userManager.GetUsersInRoleAsync("Admin");

            return admins.Count == 0;
        }

        [HttpGet]
        public async Task<IActionResult> Admin()
        {
            if (!await CanSetupAsync())
                return NotFound();

            return View(new AdminSetupViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Admin(
            AdminSetupViewModel model,
            string setupSecret)
        {
            if (!await CanSetupAsync())
                return NotFound();

            var expectedSecret = _configuration["AdminSetup:Secret"]!;

            var suppliedBytes = Encoding.UTF8.GetBytes(setupSecret ?? "");
            var expectedBytes = Encoding.UTF8.GetBytes(expectedSecret);

            if (suppliedBytes.Length != expectedBytes.Length ||
                !CryptographicOperations.FixedTimeEquals(
                    suppliedBytes, expectedBytes))
            {
                ModelState.AddModelError(
                    "setupSecret", "Setup code is incorrect.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var user = new AppUser
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim(),
                UserName = model.Email.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                EmailConfirmed = false,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(
                user, model.Password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, "Admin");

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            TempData["SetupSuccess"] =
                "Admin account created successfully. You can now log in.";

            return RedirectToAction(nameof(AdminComplete));
        }

        [HttpGet]
        public IActionResult AdminComplete()
        {
            if (TempData["SetupSuccess"] == null)
                return NotFound();

            return View();
        }
    }
}