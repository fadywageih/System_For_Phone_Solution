using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class CustomersController : Controller
    {
        private readonly AppDbContext _context;

        public CustomersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Customers
        [HttpGet]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            int pageSize = 20;

            var query = _context.Customers.AsQueryable();

            if (!string.IsNullOrEmpty(search))
                query = query.Where(c => c.Name.Contains(search) || c.PhoneNumber.Contains(search));

            var totalItems = await query.CountAsync();
            var customers = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return View(customers);
        }

        // POST: /Customers/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string phoneNumber, string? address, string? notes)
        {
            if (string.IsNullOrEmpty(name))
            {
                TempData["ErrorMessage"] = "اسم العميل مطلوب";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrEmpty(phoneNumber))
            {
                TempData["ErrorMessage"] = "رقم الهاتف مطلوب";
                return RedirectToAction(nameof(Index));
            }

            var phoneExists = await _context.Customers.AnyAsync(c => c.PhoneNumber == phoneNumber);
            if (phoneExists)
            {
                TempData["ErrorMessage"] = "رقم الهاتف مسجل بالفعل";
                return RedirectToAction(nameof(Index));
            }

            _context.Customers.Add(new Customer
            {
                Name = name,
                PhoneNumber = phoneNumber,
                Address = address,
                Notes = notes,
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"تم إضافة العميل: {name}";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Customers/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, string phoneNumber, string? address, string? notes)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null) return NotFound();

            if (string.IsNullOrEmpty(name))
            {
                TempData["ErrorMessage"] = "اسم العميل مطلوب";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrEmpty(phoneNumber))
            {
                TempData["ErrorMessage"] = "رقم الهاتف مطلوب";
                return RedirectToAction(nameof(Index));
            }

            var phoneExists = await _context.Customers.AnyAsync(c => c.PhoneNumber == phoneNumber && c.Id != id);
            if (phoneExists)
            {
                TempData["ErrorMessage"] = "رقم الهاتف مسجل لعميل آخر";
                return RedirectToAction(nameof(Index));
            }

            customer.Name = name;
            customer.PhoneNumber = phoneNumber;
            customer.Address = address;
            customer.Notes = notes;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تحديث بيانات العميل: {name}";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Customers/Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null) return NotFound();

            var hasInvoices = await _context.Invoices.AnyAsync(i => i.CustomerId == id);
            if (hasInvoices)
            {
                TempData["ErrorMessage"] = "لا يمكن حذف العميل - توجد فواتير مرتبطة به";
                return RedirectToAction(nameof(Index));
            }

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم حذف العميل: {customer.Name}";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Customers/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if (customer == null) return NotFound();

            var invoices = await _context.Invoices
                .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
                .Where(i => i.CustomerId == id)
                .OrderByDescending(i => i.CreatedAt)
                .Take(50)
                .ToListAsync();

            var debtPayments = await _context.DebtPayments
                .Include(d => d.Invoice)
                .Where(d => d.Invoice.CustomerId == id)
                .OrderByDescending(d => d.PaymentDate)
                .ToListAsync();

            ViewBag.Invoices = invoices;
            ViewBag.DebtPayments = debtPayments;
            ViewBag.TotalDebt = invoices.Where(i => i.PaymentMethod == "Credit").Sum(i => i.RemainingAmount);
            ViewBag.TotalPaid = invoices.Sum(i => i.PaidAmount);
            ViewBag.DevicesPurchased = invoices
                .SelectMany(i => i.InvoiceItems)
                .Where(ii => ii.Product != null && ii.Product.ProductType == "Device")
                .Select(ii => ii.Product!.Name + (ii.Product!.Imei != null ? $" (IMEI: {ii.Product.Imei})" : ""))
                .Distinct()
                .ToList();

            return View(customer);
        }
    }
}
