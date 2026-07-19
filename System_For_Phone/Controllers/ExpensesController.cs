using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class ExpensesController : Controller
    {
        private readonly AppDbContext _context;

        public ExpensesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Expenses
        [HttpGet]
        public async Task<IActionResult> Index(int? categoryId, DateTime? dateFrom, DateTime? dateTo, int page = 1)
        {
            int pageSize = 20;

            var query = _context.Expenses
                .Include(e => e.Category)
                .AsQueryable();

            if (categoryId.HasValue)
                query = query.Where(e => e.CategoryId == categoryId);

            if (dateFrom.HasValue)
                query = query.Where(e => e.Date >= dateFrom.Value);

            if (dateTo.HasValue)
                query = query.Where(e => e.Date <= dateTo.Value.AddDays(1));

            var totalItems = await query.CountAsync();
            var expenses = await query
                .OrderByDescending(e => e.Date)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var totalAmount = await query.SumAsync(e => e.Amount);

            ViewBag.CategoryId = categoryId;
            ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
            ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.TotalAmount = totalAmount;
            ViewBag.Categories = new SelectList(
                await _context.ExpenseCategories.Where(c => !c.IsDeleted).ToListAsync(), "Id", "Name");

            return View(expenses);
        }

        // POST: /Expenses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(decimal amount, int categoryId, DateTime date, string? notes)
        {
            if (amount <= 0)
            {
                TempData["ErrorMessage"] = "المبلغ يجب أن يكون أكبر من صفر";
                return RedirectToAction(nameof(Index));
            }

            _context.Expenses.Add(new Expense
            {
                Amount = amount,
                CategoryId = categoryId,
                Date = date,
                Notes = notes,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم إضافة المصروف: {amount:N2} ج.م";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Expenses/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var expense = await _context.Expenses.FindAsync(id);
            if (expense == null) return NotFound();

            _context.Expenses.Remove(expense);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم حذف المصروف بنجاح";
            return RedirectToAction(nameof(Index));
        }
    }
}
