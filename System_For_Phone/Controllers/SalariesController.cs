using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole("Owner", "Manager")]
    public class SalariesController : Controller
    {
        private readonly AppDbContext _context;

        public SalariesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Salaries
        [HttpGet]
        public async Task<IActionResult> Index(int? employeeId, int? month, int? year)
        {
            var query = _context.Salaries.Include(s => s.Employee).AsQueryable();

            if (employeeId.HasValue)
                query = query.Where(s => s.EmployeeId == employeeId);

            if (month.HasValue)
                query = query.Where(s => s.Month.Month == month);

            if (year.HasValue)
                query = query.Where(s => s.Month.Year == year);

            var salaries = await query.OrderByDescending(s => s.Month).Take(50).ToListAsync();

            ViewBag.Employees = new SelectList(
                await _context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync(),
                "Id", "Name");
            ViewBag.EmployeeId = employeeId;
            ViewBag.Month = month;
            ViewBag.Year = year;

            return View(salaries);
        }

        // GET: /Salaries/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Employees = new SelectList(
                await _context.Employees.Where(e => e.IsActive).OrderBy(e => e.Name).ToListAsync(),
                "Id", "Name");
            return View();
        }

        // POST: /Salaries/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int employeeId, DateTime month, decimal deductions, string? notes)
        {
            var emp = await _context.Employees.FindAsync(employeeId);
            if (emp == null) return NotFound();

            // Get undeducted advances
            var advances = await _context.SalaryAdvances
                .Where(a => a.EmployeeId == employeeId && !a.IsDeducted)
                .SumAsync(a => a.Amount);

            decimal netSalary = emp.BaseSalary - deductions - advances;

            // Create expense first
            var expense = new Expense
            {
                Amount = netSalary,
                CategoryId = 1, // مرتبات
                Date = DateTime.Now,
                Notes = $"مرتب {emp.Name} - {month:yyyy-MM}",
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            };
            _context.Expenses.Add(expense);
            await _context.SaveChangesAsync(); // Save to get ExpenseId

            // Create salary with expense link
            var salary = new Salary
            {
                EmployeeId = employeeId,
                Month = new DateTime(month.Year, month.Month, 1),
                BaseSalary = emp.BaseSalary,
                Deductions = deductions,
                Advances = advances,
                NetSalary = netSalary,
                PaymentDate = DateTime.Now,
                ExpenseId = expense.Id,
                Notes = notes,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            };

            _context.Salaries.Add(salary);

            // Mark advances as deducted
            var undeductedAdvances = await _context.SalaryAdvances
                .Where(a => a.EmployeeId == employeeId && !a.IsDeducted)
                .ToListAsync();

            foreach (var adv in undeductedAdvances)
            {
                adv.IsDeducted = true;
                adv.DeductedAt = DateTime.Now;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تسجيل مرتب {emp.Name}: {netSalary:N2} ج.م";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Salaries/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var salary = await _context.Salaries
                .Include(s => s.Expense)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (salary == null) return NotFound();

            // Delete linked expense if exists
            if (salary.ExpenseId.HasValue && salary.Expense != null)
            {
                _context.Expenses.Remove(salary.Expense);
            }

            _context.Salaries.Remove(salary);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم حذف المرتب والمصروف المرتبط به";
            return RedirectToAction(nameof(Index));
        }

        // ===== ADVANCES =====

        // POST: /Salaries/CreateAdvance
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdvance(int employeeId, decimal amount, DateTime date, string? notes)
        {
            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "المبلغ غير صحيح";
                return RedirectToAction(nameof(Index));
            }

            _context.SalaryAdvances.Add(new SalaryAdvance
            {
                EmployeeId = employeeId,
                Amount = amount,
                Date = date,
                IsDeducted = false,
                Notes = notes,
                CreatedById = HttpContext.Session.GetString("UserId")
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تسجيل سلفة بقيمة {amount:N2} ج.م";
            return RedirectToAction(nameof(Index));
        }
    }
}