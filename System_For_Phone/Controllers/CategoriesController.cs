using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole("Owner", "Manager")]
    public class CategoriesController : Controller
    {
        private readonly AppDbContext _context;

        public CategoriesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.Type)
                .ThenBy(c => c.Name)
                .ToListAsync();
            return View(categories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string type, string? description)
        {
            if (string.IsNullOrEmpty(name))
            {
                TempData["ErrorMessage"] = "اسم التصنيف مطلوب";
                return RedirectToAction(nameof(Index));
            }

            var exists = await _context.Categories.AnyAsync(c => c.Name == name && c.Type == type && !c.IsDeleted);
            if (exists)
            {
                TempData["ErrorMessage"] = "هذا التصنيف موجود بالفعل";
                return RedirectToAction(nameof(Index));
            }

            _context.Categories.Add(new Category
            {
                Name = name,
                Type = type,
                Description = description,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"تم إضافة التصنيف: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, string type, string? description)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null || category.IsDeleted)
                return NotFound();

            category.Name = name;
            category.Type = type;
            category.Description = description;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تحديث التصنيف: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null || category.IsDeleted)
                return NotFound();

            var hasProducts = await _context.Products.AnyAsync(p => p.CategoryId == id && !p.IsDeleted);
            if (hasProducts)
            {
                TempData["ErrorMessage"] = "لا يمكن حذف التصنيف - توجد منتجات مرتبطة به";
                return RedirectToAction(nameof(Index));
            }

            category.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم حذف التصنيف: {category.Name}";
            return RedirectToAction(nameof(Index));
        }
    }
}
