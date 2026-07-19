using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole("Owner", "Manager")]
    public class StorageLocationsController : Controller
    {
        private readonly AppDbContext _context;

        public StorageLocationsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var locations = await _context.StorageLocations
                .Where(l => !l.IsDeleted)
                .OrderBy(l => l.Name)
                .ToListAsync();
            return View(locations);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string? description)
        {
            if (string.IsNullOrEmpty(name))
            {
                TempData["ErrorMessage"] = "اسم المكان مطلوب";
                return RedirectToAction(nameof(Index));
            }

            _context.StorageLocations.Add(new StorageLocation
            {
                Name = name,
                Description = description
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"تم إضافة المكان: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, string? description)
        {
            var location = await _context.StorageLocations.FindAsync(id);
            if (location == null || location.IsDeleted)
                return NotFound();

            location.Name = name;
            location.Description = description;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تحديث المكان: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var location = await _context.StorageLocations.FindAsync(id);
            if (location == null || location.IsDeleted)
                return NotFound();

            var hasProducts = await _context.Products.AnyAsync(p => p.StorageLocationId == id && !p.IsDeleted);
            if (hasProducts)
            {
                TempData["ErrorMessage"] = "لا يمكن حذف المكان - توجد منتجات مرتبطة به";
                return RedirectToAction(nameof(Index));
            }

            location.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم حذف المكان: {location.Name}";
            return RedirectToAction(nameof(Index));
        }
    }
}
