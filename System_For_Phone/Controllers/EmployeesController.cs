using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole("Owner", "Manager")]
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;

        public EmployeesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.Name)
                .ToListAsync();
            return View(employees);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, decimal baseSalary, string? notes)
        {
            if (string.IsNullOrEmpty(name) || baseSalary <= 0)
            {
                TempData["ErrorMessage"] = "الاسم والمرتب الأساسي مطلوبان";
                return RedirectToAction(nameof(Index));
            }

            _context.Employees.Add(new Employee
            {
                Name = name,
                BaseSalary = baseSalary,
                Notes = notes,
                IsActive = true,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"تم إضافة الموظف: {name}";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, decimal baseSalary, string? notes)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            emp.Name = name;
            emp.BaseSalary = baseSalary;
            emp.Notes = notes;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم تحديث بيانات الموظف";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var emp = await _context.Employees.FindAsync(id);
            if (emp == null) return NotFound();

            emp.IsActive = false;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم حذف الموظف";
            return RedirectToAction(nameof(Index));
        }
    }
}
