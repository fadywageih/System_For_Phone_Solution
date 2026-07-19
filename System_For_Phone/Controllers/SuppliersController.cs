using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class SuppliersController : Controller
    {
        private readonly AppDbContext _context;

        public SuppliersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var suppliers = await _context.Suppliers
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.Name)
                .ToListAsync();
            return View(suppliers);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string? phoneNumber, string? address, string? notes)
        {
            if (string.IsNullOrEmpty(name))
            {
                TempData["ErrorMessage"] = "اسم المورد مطلوب";
                return RedirectToAction(nameof(Index));
            }

            _context.Suppliers.Add(new Supplier
            {
                Name = name,
                PhoneNumber = phoneNumber,
                Address = address,
                Notes = notes,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"تم إضافة المورد: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, string? phoneNumber, string? address, string? notes)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null || supplier.IsDeleted)
                return NotFound();

            supplier.Name = name;
            supplier.PhoneNumber = phoneNumber;
            supplier.Address = address;
            supplier.Notes = notes;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تحديث المورد: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var supplier = await _context.Suppliers.FindAsync(id);
            if (supplier == null || supplier.IsDeleted)
                return NotFound();

            var hasProducts = await _context.Products.AnyAsync(p => p.SupplierId == id && !p.IsDeleted);
            var hasDebts = await _context.SupplierDebts.AnyAsync(d => d.SupplierId == id && d.RemainingAmount > 0);

            if (hasProducts || hasDebts)
            {
                TempData["ErrorMessage"] = "لا يمكن حذف المورد - توجد منتجات أو ديون مرتبطة به";
                return RedirectToAction(nameof(Index));
            }

            supplier.IsDeleted = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم حذف المورد: {supplier.Name}";
            return RedirectToAction(nameof(Index));
        }
    }
}
