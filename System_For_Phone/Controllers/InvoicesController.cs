using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;
using System_For_Phone.Models.ViewModels.Invoices;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class InvoicesController : Controller
    {
        private readonly AppDbContext _context;

        public InvoicesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: /Invoices
        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? paymentMethod, string? status, DateTime? dateFrom, DateTime? dateTo, int page = 1)
        {
            int pageSize = 20;

            var query = _context.Invoices
                .Include(i => i.Customer)
                .AsQueryable();

            if (!string.IsNullOrEmpty(paymentMethod))
                query = query.Where(i => i.PaymentMethod == paymentMethod);

            if (!string.IsNullOrEmpty(status))
                query = query.Where(i => i.PaymentStatus == status);

            if (dateFrom.HasValue)
                query = query.Where(i => i.CreatedAt >= dateFrom.Value);

            if (dateTo.HasValue)
                query = query.Where(i => i.CreatedAt <= dateTo.Value.AddDays(1));

            if (!string.IsNullOrEmpty(search))
                query = query.Where(i => i.InvoiceNumber.Contains(search) || (i.Customer != null && i.Customer.Name.Contains(search)));

            var totalItems = await query.CountAsync();
            var invoices = await query
                .OrderByDescending(i => i.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.PaymentMethod = paymentMethod;
            ViewBag.Status = status;
            ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
            ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            return View(invoices);
        }

        // GET: /Invoices/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
            return View(new CreateInvoiceViewModel());
        }

        // POST: /Invoices/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateInvoiceViewModel model)
        {
            if (model.Items == null || !model.Items.Any())
            {
                ModelState.AddModelError("", "يجب إضافة منتج واحد على الأقل");
                ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
                return View(model);
            }

            if (model.PaymentMethod == "Credit" && !model.DueDate.HasValue)
            {
                ModelState.AddModelError("DueDate", "تاريخ الاستحقاق مطلوب للمبيعات الآجلة");
                ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
                return View(model);
            }

            // Validate stock
            foreach (var item in model.Items)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product == null || product.IsDeleted)
                {
                    ModelState.AddModelError("", $"المنتج غير موجود: {item.ProductName}");
                    ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
                    return View(model);
                }

                if (item.Quantity > product.CurrentQuantity)
                {
                    ModelState.AddModelError("", $"المخزون غير كافٍ للمنتج: {product.Name} (المتاح: {product.CurrentQuantity})");
                    ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
                    return View(model);
                }
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Generate invoice number
                var today = DateTime.Today;
                var todayCount = await _context.Invoices
                    .Where(i => i.CreatedAt.Date == today)
                    .CountAsync();
                var invoiceNumber = $"INV-{today:yyyyMMdd}-{(todayCount + 1):D4}";

                // Calculate totals
                decimal subtotal = model.Items.Sum(i => i.Subtotal);
                decimal totalDiscount = model.DiscountType == "Percentage"
                    ? subtotal * model.DiscountValue / 100
                    : model.DiscountValue;
                decimal totalAmount = subtotal - totalDiscount;

                // Calculate profit
                decimal profit = 0;
                foreach (var item in model.Items)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    profit += (item.UnitPrice - product!.PurchasePrice) * item.Quantity - item.Discount;
                }
                profit -= totalDiscount;

                var invoice = new Invoice
                {
                    InvoiceNumber = invoiceNumber,
                    CustomerId = model.CustomerId,
                    Type = "Sale",
                    DiscountType = model.DiscountType,
                    DiscountValue = model.DiscountValue,
                    Subtotal = subtotal,
                    TotalAmount = totalAmount,
                    Profit = profit,
                    PaymentMethod = model.PaymentMethod,
                    PaidAmount = model.PaymentMethod == "Cash" || model.PaymentMethod == "Transfer" ? totalAmount : model.PaidAmount,
                    RemainingAmount = model.PaymentMethod == "Credit" ? totalAmount - model.PaidAmount : 0,
                    DueDate = model.PaymentMethod == "Credit" ? model.DueDate : null,
                    PaymentStatus = model.PaymentMethod == "Credit" ? (model.PaidAmount > 0 ? "Partial" : "Unpaid") : "Paid",
                    Notes = model.Notes,
                    CreatedById = HttpContext.Session.GetString("UserId"),
                    CreatedAt = DateTime.Now
                };

                _context.Invoices.Add(invoice);
                await _context.SaveChangesAsync();

                // Add invoice items and update stock
                foreach (var item in model.Items)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);

                    _context.InvoiceItems.Add(new InvoiceItem
                    {
                        InvoiceId = invoice.Id,
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        PurchasePriceSnapshot = product!.PurchasePrice,
                        SellingPriceSnapshot = item.UnitPrice,
                        Discount = item.Discount,
                        Subtotal = item.Subtotal
                    });

                    // Update stock
                    product.CurrentQuantity -= item.Quantity;
                    product.UpdatedAt = DateTime.Now;

                    // Log inventory movement
                    _context.InventoryMovements.Add(new InventoryMovement
                    {
                        ProductId = item.ProductId,
                        Type = "بيع",
                        Quantity = item.Quantity,
                        UnitPrice = product.PurchasePrice,
                        TotalAmount = item.Quantity * product.PurchasePrice,
                        Reason = $"فاتورة رقم: {invoiceNumber}",
                        Reference = invoiceNumber,
                        CreatedById = HttpContext.Session.GetString("UserId"),
                        CreatedAt = DateTime.Now
                    });
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"تم إنشاء الفاتورة: {invoiceNumber} بنجاح";
                return RedirectToAction(nameof(Details), new { id = invoice.Id });
            }
            catch
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "حدث خطأ أثناء حفظ الفاتورة";
                ViewBag.Customers = new SelectList(await _context.Customers.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");
                return View(model);
            }
        }

        // GET: /Invoices/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Customer)
                .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
                .Include(i => i.DebtPayments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();

            return View(invoice);
        }

        // GET: /Invoices/Print/{id}
        [HttpGet]
        public async Task<IActionResult> Print(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Customer)
                .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null) return NotFound();

            ViewBag.ShopSettings = await _context.ShopSettings.FirstOrDefaultAsync();
            return View(invoice);
        }

        // POST: /Invoices/Return/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            var originalInvoice = await _context.Invoices
                .Include(i => i.InvoiceItems)
                .ThenInclude(ii => ii.Product)
                .FirstOrDefaultAsync(i => i.Id == id && i.Type == "Sale");

            if (originalInvoice == null)
            {
                TempData["ErrorMessage"] = "الفاتورة الأصلية غير موجودة";
                return RedirectToAction(nameof(Index));
            }

            // Prevent double return
            var alreadyReturned = await _context.Invoices
                .AnyAsync(i => i.Notes != null && i.Notes.Contains($"مرتجع للفاتورة: {originalInvoice.InvoiceNumber}"));
            if (alreadyReturned)
            {
                TempData["ErrorMessage"] = "تم عمل مرتجع لهذه الفاتورة بالفعل";
                return RedirectToAction(nameof(Details), new { id = originalInvoice.Id });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var today = DateTime.Today;
                var todayCount = await _context.Invoices.CountAsync(i => i.CreatedAt.Date == today);
                var returnNumber = $"RTN-{today:yyyyMMdd}-{(todayCount + 1):D4}";

                decimal returnTotal = 0;
                decimal returnProfit = 0;

                // Process each item in the original invoice
                foreach (var item in originalInvoice.InvoiceItems)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product == null) continue;

                    // Return stock
                    product.CurrentQuantity += item.Quantity;
                    product.UpdatedAt = DateTime.Now;

                    // Calculate return amounts (reverse of original)
                    returnTotal += item.Subtotal;
                    returnProfit += (item.SellingPriceSnapshot - item.PurchasePriceSnapshot) * item.Quantity - item.Discount;

                    // Log inventory movement
                    _context.InventoryMovements.Add(new InventoryMovement
                    {
                        ProductId = item.ProductId ?? 0,
                        Type = "مرتجع بيع",
                        Quantity = item.Quantity,
                        UnitPrice = item.PurchasePriceSnapshot,
                        TotalAmount = item.Quantity * item.PurchasePriceSnapshot,
                        Reason = $"مرتجع فاتورة: {originalInvoice.InvoiceNumber}",
                        Reference = returnNumber,
                        CreatedById = HttpContext.Session.GetString("UserId"),
                        CreatedAt = DateTime.Now
                    });
                }

                // Create return invoice (negative values)
                var returnInvoice = new Invoice
                {
                    InvoiceNumber = returnNumber,
                    CustomerId = originalInvoice.CustomerId,
                    Type = "Return",
                    Subtotal = returnTotal,
                    TotalAmount = -returnTotal,
                    Profit = -returnProfit,
                    DiscountType = null,
                    DiscountValue = 0,
                    PaymentMethod = "Cash",
                    PaidAmount = 0,
                    RemainingAmount = 0,
                    DueDate = null,
                    PaymentStatus = "Paid",
                    Notes = $"مرتجع للفاتورة: {originalInvoice.InvoiceNumber}",
                    CreatedById = HttpContext.Session.GetString("UserId"),
                    CreatedAt = DateTime.Now
                };

                _context.Invoices.Add(returnInvoice);
                await _context.SaveChangesAsync();

                // Add return invoice items (reverse the original items)
                foreach (var item in originalInvoice.InvoiceItems)
                {
                    _context.InvoiceItems.Add(new InvoiceItem
                    {
                        InvoiceId = returnInvoice.Id,
                        ProductId = item.ProductId,
                        ProductName = item.ProductName + " (مرتجع)",
                        Quantity = item.Quantity,
                        UnitPrice = -item.UnitPrice,
                        PurchasePriceSnapshot = item.PurchasePriceSnapshot,
                        SellingPriceSnapshot = item.SellingPriceSnapshot,
                        Discount = -item.Discount,
                        Subtotal = -item.Subtotal
                    });
                }

                // If original was credit, reduce remaining amount
                if (originalInvoice.PaymentMethod == "Credit" && originalInvoice.RemainingAmount > 0)
                {
                    originalInvoice.RemainingAmount = Math.Max(0, originalInvoice.RemainingAmount - returnTotal);
                    originalInvoice.PaidAmount += returnTotal;
                    if (originalInvoice.RemainingAmount <= 0)
                    {
                        originalInvoice.RemainingAmount = 0;
                        originalInvoice.PaymentStatus = "Paid";
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"تم إنشاء مرتجع الفاتورة: {returnNumber}";
                return RedirectToAction(nameof(Details), new { id = returnInvoice.Id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "حدث خطأ أثناء المرتجع: " + ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // AJAX: /Invoices/GetProduct?barcode=xxx
        [HttpGet]
        public async Task<IActionResult> GetProduct(string barcode)
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Barcode == barcode && !p.IsDeleted);

            if (product == null)
                return Json(new { found = false });

            return Json(new
            {
                found = true,
                id = product.Id,
                name = product.Name,
                sellingPrice = product.SellingPrice,
                currentQuantity = product.CurrentQuantity
            });
        }

        // AJAX: /Invoices/SearchProducts?term=xxx
        [HttpGet]
        public async Task<IActionResult> SearchProducts(string term)
        {
            var products = await _context.Products
                .Where(p => !p.IsDeleted && p.CurrentQuantity > 0 && (p.Name.Contains(term) || p.Barcode!.Contains(term)))
                .Take(10)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    barcode = p.Barcode,
                    sellingPrice = p.SellingPrice,
                    currentQuantity = p.CurrentQuantity
                })
                .ToListAsync();

            return Json(products);
        }
    }
}