using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TechZone.Data;
using TechZone.Models;

namespace TechZone.Controllers
{
    [Authorize(Roles = "Customer")]
    public class AddressesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public AddressesController(
            ApplicationDbContext context,
            UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // VIEW ALL ADDRESSES
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var addresses = await _context.Addresses
                .Where(a => a.UserId == user.Id)
                .OrderByDescending(a => a.IsDefault)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(addresses);
        }

        // ADD ADDRESS - GET
        [HttpGet]
        public IActionResult Create()
        {
            return View(new Address
            {
                Country = "Pakistan"
            });
        }

        // ADD ADDRESS - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Address model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            ModelState.Remove(nameof(Address.UserId));
            ModelState.Remove(nameof(Address.User));

            if (!ModelState.IsValid)
                return View(model);

            bool hasAddresses = await _context.Addresses
                .AnyAsync(a => a.UserId == user.Id);

            var address = new Address
            {
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                StreetAddress = model.StreetAddress.Trim(),
                City = model.City.Trim(),
                State = model.State.Trim(),
                PostalCode = model.PostalCode.Trim(),
                Country = model.Country.Trim(),
                UserId = user.Id,
                IsDefault = !hasAddresses,
                CreatedAt = DateTime.UtcNow
            };

            _context.Addresses.Add(address);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Address added successfully!";

            return RedirectToAction(nameof(Index));
        }

        // EDIT ADDRESS - GET
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var address = await _context.Addresses
                .FirstOrDefaultAsync(a =>
                    a.Id == id && a.UserId == user.Id);

            if (address == null)
                return NotFound();

            return View(address);
        }

        // EDIT ADDRESS - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Address model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var address = await _context.Addresses
                .FirstOrDefaultAsync(a =>
                    a.Id == id && a.UserId == user.Id);

            if (address == null)
                return NotFound();

            ModelState.Remove(nameof(Address.UserId));
            ModelState.Remove(nameof(Address.User));

            if (!ModelState.IsValid)
                return View(model);

            address.FullName = model.FullName.Trim();
            address.PhoneNumber = model.PhoneNumber.Trim();
            address.StreetAddress = model.StreetAddress.Trim();
            address.City = model.City.Trim();
            address.State = model.State.Trim();
            address.PostalCode = model.PostalCode.Trim();
            address.Country = model.Country.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = "Address updated successfully!";

            return RedirectToAction(nameof(Index));
        }

        // DELETE ADDRESS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var address = await _context.Addresses
                .FirstOrDefaultAsync(a =>
                    a.Id == id && a.UserId == user.Id);

            if (address == null)
                return NotFound();

            bool wasDefault = address.IsDefault;

            _context.Addresses.Remove(address);
            await _context.SaveChangesAsync();

            if (wasDefault)
            {
                var nextAddress = await _context.Addresses
                    .Where(a => a.UserId == user.Id)
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefaultAsync();

                if (nextAddress != null)
                {
                    nextAddress.IsDefault = true;
                    await _context.SaveChangesAsync();
                }
            }

            TempData["Success"] = "Address deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        // SET DEFAULT ADDRESS
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetDefault(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var address = await _context.Addresses
                .FirstOrDefaultAsync(a =>
                    a.Id == id && a.UserId == user.Id);

            if (address == null)
                return NotFound();

            var addresses = await _context.Addresses
                .Where(a => a.UserId == user.Id)
                .ToListAsync();

            foreach (var item in addresses)
                item.IsDefault = item.Id == id;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Default address updated!";

            return RedirectToAction(nameof(Index));
        }
    }
}