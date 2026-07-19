using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;
using System_For_Phone.Models.ViewModels.Settings;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole("Owner", "Manager")]
    public class SettingsController : Controller
    {
        private readonly AppDbContext _context;

        public SettingsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var settings = await _context.ShopSettings.FirstOrDefaultAsync();

            var model = new ShopSettingsViewModel();
            if (settings != null)
            {
                model.ShopName = settings.ShopName;
                model.PhoneNumber = settings.PhoneNumber;
                model.Address = settings.Address;
                model.Currency = settings.Currency;
                model.TaxNumber = settings.TaxNumber;
                model.IsSetupComplete = settings.IsSetupComplete;
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ShopSettingsViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var settings = await _context.ShopSettings.FirstOrDefaultAsync();
            bool isFirstSetup = settings == null;

            if (settings == null)
            {
                settings = new ShopSettings
                {
                    CreatedAt = DateTime.Now
                };
                _context.ShopSettings.Add(settings);
            }

            settings.ShopName = model.ShopName;
            settings.PhoneNumber = model.PhoneNumber;
            settings.Address = model.Address;
            settings.Currency = model.Currency;
            settings.TaxNumber = model.TaxNumber;
            settings.IsSetupComplete = true;
            settings.UpdatedAt = DateTime.Now;

            await _context.SaveChangesAsync();

            // If first time setup, seed default data
            if (isFirstSetup)
            {
                await SeedDefaultData();
            }

            TempData["SuccessMessage"] = isFirstSetup
                ? "تم إعداد المحل بنجاح وإنشاء البيانات الافتراضية"
                : "تم تحديث إعدادات المحل بنجاح";

            return RedirectToAction("Index", "Dashboard");
        }

        private async Task SeedDefaultData()
        {
            // Seed Categories
            var categories = new List<Category>
            {
                new() { Name = "أجهزة", Type = "Device", CreatedAt = DateTime.Now },
                new() { Name = "شواحن", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "كابلات", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "سماعات", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "واقيات شاشة", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "كفرات", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "باور بانك", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "حوامل", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "كروت ذاكرة", Type = "Accessory", CreatedAt = DateTime.Now },
                new() { Name = "إكسسوارات متنوعة", Type = "Accessory", CreatedAt = DateTime.Now }
            };

            if (!await _context.Categories.AnyAsync())
                _context.Categories.AddRange(categories);

            // Seed Storage Locations
            var locations = new List<StorageLocation>
            {
                new() { Name = "رف 1", Description = "الرف الأمامي" },
                new() { Name = "رف 2", Description = "الرف الخلفي" },
                new() { Name = "فاترينة أمامية", Description = "فاترينة العرض الرئيسية" },
                new() { Name = "درج 1", Description = "درج التخزين 1" },
                new() { Name = "درج 2", Description = "درج التخزين 2" },
                new() { Name = "مخزن خلفي", Description = "المخزن الخلفي" }
            };

            if (!await _context.StorageLocations.AnyAsync())
                _context.StorageLocations.AddRange(locations);

            // Seed Expense Categories
            var expenseCategories = new List<ExpenseCategory>
            {
                new() { Name = "مرتبات" },
                new() { Name = "إيجار" },
                new() { Name = "كهرباء" },
                new() { Name = "صيانة محل" },
                new() { Name = "تسويق" },
                new() { Name = "مصروفات أخرى" }
            };

            if (!await _context.ExpenseCategories.AnyAsync())
                _context.ExpenseCategories.AddRange(expenseCategories);

            await _context.SaveChangesAsync();
        }
    }
}
