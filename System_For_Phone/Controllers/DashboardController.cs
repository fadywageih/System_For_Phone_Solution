using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Models.ViewModels.Dashboard;

namespace System_For_Phone.Controllers
{
    public class DashboardController : Controller
    {
        private readonly AppDbContext _context;

        public DashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (HttpContext.Session.GetString("UserId") == null)
                return RedirectToAction("Login", "Account");

            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var thirtyDaysAgo = today.AddDays(-30);

            var model = new DashboardViewModel();

            // Today - separate Sale and Return
            var todaySaleInvoices = await _context.Invoices
                .Where(i => i.CreatedAt.Date == today && i.Type == "Sale")
                .ToListAsync();

            var todayReturnInvoices = await _context.Invoices
                .Where(i => i.CreatedAt.Date == today && i.Type == "Return")
                .ToListAsync();

            // Revenue = Sales - Returns (absolute values)
            model.TodayRevenue = todaySaleInvoices.Sum(i => i.TotalAmount)
                                 - todayReturnInvoices.Sum(i => Math.Abs(i.TotalAmount));

            // Profit = Sales Profit - Returns Profit (absolute values)
            model.TodayProfit = todaySaleInvoices.Sum(i => i.Profit)
                                - todayReturnInvoices.Sum(i => Math.Abs(i.Profit));

            // Month
            var monthSaleInvoices = await _context.Invoices
                .Where(i => i.CreatedAt >= monthStart && i.Type == "Sale")
                .ToListAsync();

            var monthReturnInvoices = await _context.Invoices
                .Where(i => i.CreatedAt >= monthStart && i.Type == "Return")
                .ToListAsync();

            model.MonthRevenue = monthSaleInvoices.Sum(i => i.TotalAmount)
                                 - monthReturnInvoices.Sum(i => Math.Abs(i.TotalAmount));

            model.MonthProfit = monthSaleInvoices.Sum(i => i.Profit)
                                - monthReturnInvoices.Sum(i => Math.Abs(i.Profit));

            // Device vs Accessory - from Sale invoices only, minus Returns
            var todaySaleItems = await _context.InvoiceItems
                .Include(i => i.Invoice)
                .Include(i => i.Product)
                .Where(i => i.Invoice.CreatedAt.Date == today && i.Invoice.Type == "Sale"
                            && i.Product != null)
                .ToListAsync();

            var todayReturnItems = await _context.InvoiceItems
                .Include(i => i.Invoice)
                .Include(i => i.Product)
                .Where(i => i.Invoice.CreatedAt.Date == today && i.Invoice.Type == "Return"
                            && i.Product != null)
                .ToListAsync();

            model.TodayDeviceSales = todaySaleItems
                .Where(i => i.Product!.ProductType == "Device")
                .Sum(i => i.Subtotal)
                - todayReturnItems
                .Where(i => i.Product!.ProductType == "Device")
                .Sum(i => Math.Abs(i.Subtotal));

            model.TodayAccessorySales = todaySaleItems
                .Where(i => i.Product!.ProductType == "Accessory")
                .Sum(i => i.Subtotal)
                - todayReturnItems
                .Where(i => i.Product!.ProductType == "Accessory")
                .Sum(i => Math.Abs(i.Subtotal));

            // Inventory Value
            model.InventoryValue = await _context.Products
                .Where(p => !p.IsDeleted)
                .SumAsync(p => p.CurrentQuantity * p.PurchasePrice);

            // Total Sales Count (Sale only)
            model.TotalSales = await _context.Invoices
                .Where(i => i.Type == "Sale")
                .CountAsync();

            // Low Stock & Out of Stock
            model.LowStockCount = await _context.Products
                .Where(p => !p.IsDeleted && p.CurrentQuantity > 0 && p.CurrentQuantity <= p.ReorderLevel)
                .CountAsync();

            model.OutOfStockCount = await _context.Products
                .Where(p => !p.IsDeleted && p.CurrentQuantity == 0)
                .CountAsync();

            // Customers
            model.CustomerCount = await _context.Customers.CountAsync();
            model.NewCustomersThisMonth = await _context.Customers
                .Where(c => c.CreatedAt >= monthStart)
                .CountAsync();

            // Debts
            model.TotalCustomerDebts = await _context.Invoices
                .Where(i => i.PaymentMethod == "Credit" && i.RemainingAmount > 0)
                .SumAsync(i => i.RemainingAmount);

            model.TotalSupplierDebts = await _context.SupplierDebts
                .Where(s => s.RemainingAmount > 0)
                .SumAsync(s => s.RemainingAmount);

            model.OverdueDebtsCount = await _context.Invoices
                .Where(i => i.PaymentMethod == "Credit" && i.RemainingAmount > 0 && i.DueDate < today)
                .CountAsync();

            // Stagnant Products
            var soldProductIds = await _context.InvoiceItems
                .Where(ii => ii.Invoice.CreatedAt >= thirtyDaysAgo && ii.Invoice.Type == "Sale")
                .Select(ii => ii.ProductId)
                .Distinct()
                .ToListAsync();

            model.StagnantProductsCount = await _context.Products
                .Where(p => !p.IsDeleted && p.CurrentQuantity > 0 && !soldProductIds.Contains(p.Id))
                .CountAsync();

            // Active Repair Jobs
            model.ActiveRepairJobsCount = await _context.RepairJobs
                .Where(r => r.Status != "Delivered" && r.Status != "Cancelled")
                .CountAsync();

            ViewBag.DisplayName = HttpContext.Session.GetString("DisplayName");
            ViewBag.CategoriesCount = await _context.Categories.Where(c => !c.IsDeleted).CountAsync();
            ViewBag.LocationsCount = await _context.StorageLocations.Where(l => !l.IsDeleted).CountAsync();

            return View(model);
        }
    }
}