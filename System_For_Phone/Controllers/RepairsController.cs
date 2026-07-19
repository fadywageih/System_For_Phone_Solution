using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class RepairsController : Controller
    {
        private readonly AppDbContext _context;

        public RepairsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Repairs
        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? search, int page = 1)
        {
            int pageSize = 20;

            var query = _context.RepairJobs
                .Include(r => r.Customer)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(r => r.Status == status);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(r => r.TicketNumber.Contains(search) || r.DeviceModel.Contains(search) ||
                    (r.Customer != null && r.Customer.Name.Contains(search)) ||
                    (r.Imei != null && r.Imei.Contains(search)));

            var totalItems = await query.CountAsync();
            var repairs = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.Search = search;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.ActiveCount = await _context.RepairJobs.CountAsync(r => r.Status != "Delivered" && r.Status != "Cancelled");

            return View(repairs);
        }

        // GET: /Repairs/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
            ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted && p.CurrentQuantity > 0).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
            return View();
        }

        // POST: /Repairs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int customerId, string deviceModel, string? imei,
            string? faultDescription, string? diagnosisNotes, decimal? estimatedCost,
            DateTime receivedDate, DateTime? promisedDate, string? notes,
            List<int>? partIds, List<int>? partQuantities, List<decimal>? partPrices,
            int warrantyDays = 30)
        {
            if (string.IsNullOrEmpty(deviceModel))
            {
                TempData["ErrorMessage"] = "موديل الجهاز مطلوب";
                return RedirectToAction(nameof(Create));
            }

            // Generate ticket number
            var today = DateTime.Today;
            var todayCount = await _context.RepairJobs.CountAsync(r => r.CreatedAt.Date == today);
            var ticketNumber = $"RPR-{today:yyyyMMdd}-{(todayCount + 1):D3}";

            var repair = new RepairJob
            {
                TicketNumber = ticketNumber,
                CustomerId = customerId,
                DeviceModel = deviceModel,
                Imei = imei,
                FaultDescription = faultDescription,
                DiagnosisNotes = diagnosisNotes,
                Status = "Received",
                EstimatedCost = estimatedCost,
                ReceivedDate = receivedDate,
                PromisedDate = promisedDate,
                WarrantyDays = warrantyDays,
                Notes = notes,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            };

            _context.RepairJobs.Add(repair);
            await _context.SaveChangesAsync();

            // Add parts if selected
            if (partIds != null && partIds.Count > 0)
            {
                for (int i = 0; i < partIds.Count; i++)
                {
                    var product = await _context.Products.FindAsync(partIds[i]);
                    if (product == null || product.CurrentQuantity < (partQuantities?[i] ?? 1))
                    {
                        TempData["ErrorMessage"] = $"المخزون غير كافٍ للقطعة: {product?.Name}";
                        continue;
                    }

                    var qty = partQuantities?[i] ?? 1;
                    var price = partPrices?[i] ?? product.SellingPrice;

                    _context.RepairJobItems.Add(new RepairJobItem
                    {
                        RepairJobId = repair.Id,
                        ProductId = partIds[i],
                        Quantity = qty,
                        UnitPrice = price,
                        Subtotal = qty * price
                    });

                    // Deduct stock
                    product.CurrentQuantity -= qty;
                    product.UpdatedAt = DateTime.Now;

                    _context.InventoryMovements.Add(new InventoryMovement
                    {
                        ProductId = partIds[i],
                        Type = "صرف صيانة",
                        Quantity = qty,
                        UnitPrice = product.PurchasePrice,
                        TotalAmount = qty * product.PurchasePrice,
                        Reason = $"أمر صيانة: {ticketNumber}",
                        Reference = ticketNumber,
                        CreatedById = HttpContext.Session.GetString("UserId"),
                        CreatedAt = DateTime.Now
                    });
                }

                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"تم إنشاء أمر الصيانة: {ticketNumber}";
            return RedirectToAction(nameof(Details), new { id = repair.Id });
        }

        // GET: /Repairs/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var repair = await _context.RepairJobs
                .Include(r => r.Customer)
                .Include(r => r.RepairJobItems)
                .ThenInclude(ri => ri.Product)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (repair == null) return NotFound();

            return View(repair);
        }

        // POST: /Repairs/UpdateStatus
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status, decimal? finalCost)
        {
            var repair = await _context.RepairJobs
                .Include(r => r.RepairJobItems)
                .ThenInclude(ri => ri.Product)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (repair == null) return NotFound();

            repair.Status = status;

            if (status == "Delivered")
            {
                repair.DeliveredDate = DateTime.Now;
                if (finalCost.HasValue) repair.FinalCost = finalCost;
            }

            if (status == "Cancelled")
            {
                // Return parts to stock
                foreach (var item in repair.RepairJobItems)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product != null)
                    {
                        product.CurrentQuantity += item.Quantity;
                        product.UpdatedAt = DateTime.Now;

                        _context.InventoryMovements.Add(new InventoryMovement
                        {
                            ProductId = item.ProductId ?? 0,
                            Type = "مرتجع صيانة",
                            Quantity = item.Quantity,
                            UnitPrice = product.PurchasePrice,
                            TotalAmount = item.Quantity * product.PurchasePrice,
                            Reason = $"إلغاء أمر صيانة: {repair.TicketNumber}",
                            Reference = repair.TicketNumber,
                            CreatedById = HttpContext.Session.GetString("UserId"),
                            CreatedAt = DateTime.Now
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تحديث حالة الصيانة إلى: {status}";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Repairs/ConvertToInvoice/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConvertToInvoice(int id, decimal serviceCharge)
        {
            var repair = await _context.RepairJobs
                .Include(r => r.Customer)
                .Include(r => r.RepairJobItems)
                .ThenInclude(ri => ri.Product)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (repair == null) return NotFound();

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var today = DateTime.Today;
                var todayCount = await _context.Invoices.CountAsync(i => i.CreatedAt.Date == today);
                var invoiceNumber = $"INV-{today:yyyyMMdd}-{(todayCount + 1):D4}";

                var invoice = new Invoice
                {
                    InvoiceNumber = invoiceNumber,
                    CustomerId = repair.CustomerId,
                    Type = "Sale",
                    PaymentMethod = "Cash",
                    PaidAmount = 0,
                    RemainingAmount = 0,
                    PaymentStatus = "Paid",
                    Notes = $"فاتورة صيانة: {repair.TicketNumber}",
                    CreatedById = HttpContext.Session.GetString("UserId"),
                    CreatedAt = DateTime.Now
                };

                decimal totalAmount = serviceCharge;
                decimal totalProfit = serviceCharge; // Service is pure profit (no purchase cost)

                // Add service item
                invoice.InvoiceItems = new List<InvoiceItem>();

                // Add parts items
                foreach (var item in repair.RepairJobItems)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    var profit = (item.UnitPrice - (product?.PurchasePrice ?? 0)) * item.Quantity;

                    invoice.InvoiceItems.Add(new InvoiceItem
                    {
                        ProductId = item.ProductId,
                        ProductName = product?.Name ?? "قطعة غيار",
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        PurchasePriceSnapshot = product?.PurchasePrice ?? 0,
                        SellingPriceSnapshot = item.UnitPrice,
                        Discount = 0,
                        Subtotal = item.Subtotal
                    });

                    totalAmount += item.Subtotal;
                    totalProfit += profit;
                }

                invoice.Subtotal = totalAmount;
                invoice.TotalAmount = totalAmount;
                invoice.Profit = totalProfit;
                invoice.PaidAmount = totalAmount;

                _context.Invoices.Add(invoice);

                // Update repair
                repair.Status = "Delivered";
                repair.DeliveredDate = DateTime.Now;
                repair.FinalCost = totalAmount;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"تم تحويل الصيانة لفاتورة: {invoiceNumber}";
                return RedirectToAction("Details", "Invoices", new { id = invoice.Id });
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "حدث خطأ أثناء التحويل";
                return RedirectToAction(nameof(Details), new { id });
            }
        }
    }
}
