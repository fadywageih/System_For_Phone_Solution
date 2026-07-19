using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;
using System_For_Phone.Models.ViewModels.Debts;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class DebtsController : Controller
    {
        private readonly AppDbContext _context;

        public DebtsController(AppDbContext context)
        {
            _context = context;
        }

        // ===== CUSTOMER DEBTS =====

        // GET: /Debts
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var debts = await _context.Invoices
                .Include(i => i.Customer)
                .Where(i => i.PaymentMethod == "Credit" && i.RemainingAmount > 0)
                .GroupBy(i => i.CustomerId)
                .Select(g => new
                {
                    CustomerId = g.Key,
                    CustomerName = g.First().Customer != null ? g.First().Customer!.Name : "عميل نقدي",
                    TotalDebt = g.Sum(i => i.TotalAmount),
                    TotalPaid = g.Sum(i => i.PaidAmount),
                    Remaining = g.Sum(i => i.RemainingAmount),
                    InvoiceCount = g.Count(),
                    OverdueCount = g.Count(i => i.DueDate < DateTime.Today),
                    Invoices = g.OrderByDescending(i => i.CreatedAt).ToList()
                })
                .OrderByDescending(d => d.Remaining)
                .ToListAsync();

            return View(debts);
        }

        // POST: /Debts/Pay
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(DebtPaymentViewModel model)
        {
            if (!ModelState.IsValid)
                return RedirectToAction(nameof(Index));

            var invoice = await _context.Invoices.FindAsync(model.InvoiceId);
            if (invoice == null || invoice.RemainingAmount <= 0)
            {
                TempData["ErrorMessage"] = "الفاتورة غير موجودة أو مدفوعة بالكامل";
                return RedirectToAction(nameof(Index));
            }

            if (model.Amount > invoice.RemainingAmount)
            {
                TempData["ErrorMessage"] = "المبلغ أكبر من المبلغ المتبقي";
                return RedirectToAction(nameof(Index));
            }

            _context.DebtPayments.Add(new DebtPayment
            {
                InvoiceId = model.InvoiceId,
                Amount = model.Amount,
                PaymentMethod = model.PaymentMethod,
                PaymentDate = model.PaymentDate,
                Notes = model.Notes,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            invoice.PaidAmount += model.Amount;
            invoice.RemainingAmount -= model.Amount;

            if (invoice.RemainingAmount <= 0)
            {
                invoice.RemainingAmount = 0;
                invoice.PaymentStatus = "Paid";
            }
            else
            {
                invoice.PaymentStatus = "Partial";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تسجيل دفعة بقيمة {model.Amount:N2} ج.م";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Debts/CustomerInvoices/{customerId}
        [HttpGet]
        public async Task<IActionResult> CustomerInvoices(int customerId)
        {
            var customer = await _context.Customers.FindAsync(customerId);
            if (customer == null) return NotFound();

            var invoices = await _context.Invoices
                .Include(i => i.DebtPayments)
                .Where(i => i.CustomerId == customerId && i.PaymentMethod == "Credit")
                .OrderByDescending(i => i.CreatedAt)
                .ToListAsync();

            ViewBag.Customer = customer;
            ViewBag.PaymentMethods = new List<SelectListItem>
            {
                new("كاش", "Cash"),
                new("تحويل", "Transfer")
            };

            return View(invoices);
        }

        // ===== SUPPLIER DEBTS =====

        // GET: /Debts/Suppliers
        [HttpGet]
        public async Task<IActionResult> Suppliers()
        {
            var debts = await _context.SupplierDebts
                .Include(d => d.Supplier)
                .Include(d => d.SupplierDebtPayments)
                .Where(d => d.RemainingAmount > 0)
                .OrderBy(d => d.DueDate)
                .ToListAsync();

            ViewBag.Suppliers = new SelectList(
                await _context.Suppliers.Where(s => !s.IsDeleted).OrderBy(s => s.Name).ToListAsync(),
                "Id", "Name");

            return View(debts);
        }

        // POST: /Debts/CreateSupplierDebt
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSupplierDebt(SupplierDebtViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "بيانات المديونية غير صحيحة";
                return RedirectToAction(nameof(Suppliers));
            }

            _context.SupplierDebts.Add(new SupplierDebt
            {
                SupplierId = model.SupplierId,
                Amount = model.Amount,
                PaidAmount = 0,
                RemainingAmount = model.Amount,
                DueDate = model.DueDate,
                Status = "Unpaid",
                Notes = model.Notes,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم تسجيل مديونية المورد بنجاح";
            return RedirectToAction(nameof(Suppliers));
        }

        // POST: /Debts/PaySupplier
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PaySupplier(SupplierDebtPaymentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "بيانات السداد غير صحيحة";
                return RedirectToAction(nameof(Suppliers));
            }

            var debt = await _context.SupplierDebts.FindAsync(model.SupplierDebtId);
            if (debt == null || debt.RemainingAmount <= 0)
            {
                TempData["ErrorMessage"] = "المديونية غير موجودة أو مدفوعة بالكامل";
                return RedirectToAction(nameof(Suppliers));
            }

            if (model.Amount > debt.RemainingAmount)
            {
                TempData["ErrorMessage"] = "المبلغ أكبر من المبلغ المتبقي";
                return RedirectToAction(nameof(Suppliers));
            }

            _context.SupplierDebtPayments.Add(new SupplierDebtPayment
            {
                SupplierDebtId = model.SupplierDebtId,
                Amount = model.Amount,
                PaymentMethod = model.PaymentMethod,
                PaymentDate = model.PaymentDate,
                Notes = model.Notes,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            debt.PaidAmount += model.Amount;
            debt.RemainingAmount -= model.Amount;

            if (debt.RemainingAmount <= 0)
            {
                debt.RemainingAmount = 0;
                debt.Status = "Paid";
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تسجيل دفعة للمورد بقيمة {model.Amount:N2} ج.م";
            return RedirectToAction(nameof(Suppliers));
        }
    }
}
