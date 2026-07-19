using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class ReportsController : Controller
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Reports/Revenue
        [HttpGet]
        public async Task<IActionResult> Revenue(string period = "today")
        {
            DateTime startDate = DateTime.Today;
            DateTime endDate = DateTime.Today.AddDays(1);

            switch (period)
            {
                case "week":
                    startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
                    break;
                case "month":
                    startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                    break;
                case "year":
                    startDate = new DateTime(DateTime.Today.Year, 1, 1);
                    break;
            }

            var invoices = await _context.Invoices
                .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
                .Where(i => i.CreatedAt >= startDate && i.CreatedAt <= endDate)
                .ToListAsync();

            var saleInvoices = invoices.Where(i => i.Type == "Sale").ToList();
            var returnInvoices = invoices.Where(i => i.Type == "Return").ToList();

            // Revenue = Sales - Returns
            var totalRevenue = saleInvoices.Sum(i => i.TotalAmount) - returnInvoices.Sum(i => Math.Abs(i.TotalAmount));

            ViewBag.Period = period;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.TotalRevenue = totalRevenue;
            ViewBag.CashRevenue = saleInvoices.Where(i => i.PaymentMethod == "Cash").Sum(i => i.TotalAmount);
            ViewBag.TransferRevenue = saleInvoices.Where(i => i.PaymentMethod == "Transfer").Sum(i => i.TotalAmount);
            ViewBag.CreditRevenue = saleInvoices.Where(i => i.PaymentMethod == "Credit").Sum(i => i.TotalAmount);

            // Device/Accessory from Sale only minus Returns
            var saleDeviceRevenue = saleInvoices
                .SelectMany(i => i.InvoiceItems)
                .Where(ii => ii.Product != null && ii.Product.ProductType == "Device")
                .Sum(ii => ii.Subtotal);
            var returnDeviceRevenue = returnInvoices
                .SelectMany(i => i.InvoiceItems)
                .Where(ii => ii.Product != null && ii.Product.ProductType == "Device")
                .Sum(ii => Math.Abs(ii.Subtotal));
            ViewBag.DeviceRevenue = saleDeviceRevenue - returnDeviceRevenue;

            var saleAccessoryRevenue = saleInvoices
                .SelectMany(i => i.InvoiceItems)
                .Where(ii => ii.Product != null && ii.Product.ProductType == "Accessory")
                .Sum(ii => ii.Subtotal);
            var returnAccessoryRevenue = returnInvoices
                .SelectMany(i => i.InvoiceItems)
                .Where(ii => ii.Product != null && ii.Product.ProductType == "Accessory")
                .Sum(ii => Math.Abs(ii.Subtotal));
            ViewBag.AccessoryRevenue = saleAccessoryRevenue - returnAccessoryRevenue;

            ViewBag.InvoiceCount = saleInvoices.Count;

            return View();
        }

        // GET: /Reports/Profit
        [HttpGet]
        public async Task<IActionResult> Profit(string period = "today")
        {
            DateTime startDate = DateTime.Today;
            DateTime endDate = DateTime.Today.AddDays(1);

            switch (period)
            {
                case "week":
                    startDate = DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);
                    break;
                case "month":
                    startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                    break;
                case "year":
                    startDate = new DateTime(DateTime.Today.Year, 1, 1);
                    break;
            }

            var saleProfit = await _context.Invoices
                .Where(i => i.CreatedAt >= startDate && i.CreatedAt <= endDate && i.Type == "Sale")
                .SumAsync(i => i.Profit);

            var returnProfit = await _context.Invoices
                .Where(i => i.CreatedAt >= startDate && i.CreatedAt <= endDate && i.Type == "Return")
                .SumAsync(i => i.Profit); // This is already negative

            var expenses = await _context.Expenses
                .Where(e => e.Date >= startDate && e.Date <= endDate)
                .SumAsync(e => e.Amount);

            var grossProfit = saleProfit + returnProfit; // returnProfit is negative

            ViewBag.Period = period;
            ViewBag.StartDate = startDate;
            ViewBag.EndDate = endDate;
            ViewBag.GrossProfit = grossProfit;
            ViewBag.TotalExpenses = expenses;
            ViewBag.NetProfit = grossProfit - expenses;

            return View();
        }

        // GET: /Reports/Warranty
        [HttpGet]
        public async Task<IActionResult> Warranty(string filter = "all")
        {
            var soldDevices = await _context.InvoiceItems
                .Include(ii => ii.Invoice)
                .ThenInclude(i => i.Customer)
                .Include(ii => ii.Product)
                .Where(ii => ii.Product != null && ii.Product.HasWarranty && ii.Invoice.Type == "Sale")
                .Select(ii => new
                {
                    ProductName = ii.Product!.Name,
                    Imei = ii.Product.Imei,
                    CustomerName = ii.Invoice.Customer != null ? ii.Invoice.Customer.Name : "—",
                    SaleDate = ii.Invoice.CreatedAt,
                    WarrantyDays = ii.Product.WarrantyDurationDays ?? 0,
                    WarrantyExpiry = ii.Invoice.CreatedAt.AddDays(ii.Product.WarrantyDurationDays ?? 0)
                })
                .Distinct()
                .ToListAsync();

            var today = DateTime.Today;

            switch (filter)
            {
                case "expiring":
                    soldDevices = soldDevices.Where(d => d.WarrantyExpiry >= today && d.WarrantyExpiry <= today.AddDays(30)).ToList();
                    break;
                case "expired":
                    soldDevices = soldDevices.Where(d => d.WarrantyExpiry < today).ToList();
                    break;
            }

            ViewBag.Filter = filter;
            ViewBag.Today = today;
            return View(soldDevices);
        }

        // GET: /Reports/Index
        [HttpGet]
        public IActionResult Index()
        {
            return RedirectToAction("Revenue");
        }
    }
}