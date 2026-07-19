using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;
using System_For_Phone.Models.ViewModels.Inventory;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class InventoryController : Controller
    {
        private readonly AppDbContext _context;

        public InventoryController(AppDbContext context)
        {
            _context = context;
        }

        // ===== ADD STOCK =====
        [HttpGet]
        public async Task<IActionResult> AddStock()
        {
            ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
            ViewBag.Suppliers = new SelectList(await _context.Suppliers.Where(s => !s.IsDeleted).ToListAsync(), "Id", "Name");
            return View(new AddStockViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStock(AddStockViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
                ViewBag.Suppliers = new SelectList(await _context.Suppliers.Where(s => !s.IsDeleted).ToListAsync(), "Id", "Name");
                return View(model);
            }

            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null || product.IsDeleted)
            {
                ModelState.AddModelError("ProductId", "المنتج غير موجود");
                return View(model);
            }

            // Update quantity
            product.CurrentQuantity += model.Quantity;

            // Update purchase price if changed
            if (model.PurchasePrice.HasValue && model.PurchasePrice != product.PurchasePrice)
            {
                product.PurchasePrice = model.PurchasePrice.Value;
            }

            product.UpdatedAt = DateTime.Now;

            // Log movement
            _context.InventoryMovements.Add(new InventoryMovement
            {
                ProductId = model.ProductId,
                Type = "اضافة",
                Quantity = model.Quantity,
                UnitPrice = product.PurchasePrice,
                TotalAmount = model.Quantity * product.PurchasePrice,
                Reason = model.Reason ?? "توريد من المورد",
                Reference = model.SupplierId.HasValue ? $"مورد رقم: {model.SupplierId}" : null,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تمت إضافة {model.Quantity} قطعة للمنتج: {product.Name}";
            return RedirectToAction("Movements");
        }

        // ===== DEDUCT STOCK =====
        [HttpGet]
        public async Task<IActionResult> DeductStock()
        {
            ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
            return View(new DeductStockViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeductStock(DeductStockViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
                return View(model);
            }

            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null || product.IsDeleted)
            {
                ModelState.AddModelError("ProductId", "المنتج غير موجود");
                return View(model);
            }

            if (model.Quantity > product.CurrentQuantity)
            {
                ModelState.AddModelError("Quantity", $"المخزون غير كافٍ. المتاح: {product.CurrentQuantity}");
                ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
                return View(model);
            }

            product.CurrentQuantity -= model.Quantity;
            product.UpdatedAt = DateTime.Now;

            _context.InventoryMovements.Add(new InventoryMovement
            {
                ProductId = model.ProductId,
                Type = "صرف",
                Quantity = model.Quantity,
                UnitPrice = product.PurchasePrice,
                TotalAmount = model.Quantity * product.PurchasePrice,
                Reason = model.Reason,
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم صرف {model.Quantity} قطعة من المنتج: {product.Name}";
            return RedirectToAction("Movements");
        }

        // ===== RETURN TO SUPPLIER =====
        [HttpGet]
        public async Task<IActionResult> ReturnToSupplier()
        {
            ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
            ViewBag.Suppliers = new SelectList(await _context.Suppliers.Where(s => !s.IsDeleted).ToListAsync(), "Id", "Name");
            return View(new ReturnToSupplierViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReturnToSupplier(ReturnToSupplierViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
                ViewBag.Suppliers = new SelectList(await _context.Suppliers.Where(s => !s.IsDeleted).ToListAsync(), "Id", "Name");
                return View(model);
            }

            var product = await _context.Products.FindAsync(model.ProductId);
            if (product == null || product.IsDeleted)
            {
                ModelState.AddModelError("ProductId", "المنتج غير موجود");
                return View(model);
            }

            if (model.Quantity > product.CurrentQuantity)
            {
                ModelState.AddModelError("Quantity", $"المخزون غير كافٍ. المتاح: {product.CurrentQuantity}");
                return View(model);
            }

            product.CurrentQuantity -= model.Quantity;
            product.UpdatedAt = DateTime.Now;

            _context.InventoryMovements.Add(new InventoryMovement
            {
                ProductId = model.ProductId,
                Type = "مرتجع",
                Quantity = model.Quantity,
                UnitPrice = product.PurchasePrice,
                TotalAmount = model.Quantity * product.PurchasePrice,
                Reason = model.Reason,
                Reference = $"مورد رقم: {model.SupplierId}",
                CreatedById = HttpContext.Session.GetString("UserId"),
                CreatedAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم إرجاع {model.Quantity} قطعة من المنتج: {product.Name} للمورد";
            return RedirectToAction("Movements");
        }

        // ===== STOCK COUNT =====
        [HttpGet]
        public async Task<IActionResult> StockCount()
        {
            var products = await _context.Products
                .Where(p => !p.IsDeleted)
                .OrderBy(p => p.Category!.Name)
                .ThenBy(p => p.Name)
                .ToListAsync();

            var model = products.Select(p => new StockCountItemViewModel
            {
                ProductId = p.Id,
                ProductName = $"{p.Name} ({p.Category?.Name ?? "—"})",
                SystemQuantity = p.CurrentQuantity,
                ActualQuantity = p.CurrentQuantity
            }).ToList();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StockCount(List<StockCountItemViewModel> model)
        {
            int discrepancies = 0;
            int surplus = 0;
            int shortage = 0;

            foreach (var item in model)
            {
                var product = await _context.Products.FindAsync(item.ProductId);
                if (product == null) continue;

                int difference = item.ActualQuantity - item.SystemQuantity;

                if (difference != 0)
                {
                    discrepancies++;
                    if (difference > 0) surplus++;
                    else shortage++;

                    product.CurrentQuantity = item.ActualQuantity;
                    product.UpdatedAt = DateTime.Now;

                    _context.InventoryMovements.Add(new InventoryMovement
                    {
                        ProductId = item.ProductId,
                        Type = "جرد",
                        Quantity = Math.Abs(difference),
                        UnitPrice = product.PurchasePrice,
                        TotalAmount = Math.Abs(difference) * product.PurchasePrice,
                        Reason = $"تسوية جرد - {item.Notes}".Trim(),
                        CreatedById = HttpContext.Session.GetString("UserId"),
                        CreatedAt = DateTime.Now
                    });
                }
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم الجرد: {model.Count} منتج، {discrepancies} فروقات ({surplus} زيادة، {shortage} عجز)";
            return RedirectToAction("Movements");
        }

        // ===== MOVEMENTS HISTORY =====
        [HttpGet]
        public async Task<IActionResult> Movements(int? productId, string? type, DateTime? startDate, DateTime? endDate, int page = 1)
        {
            int pageSize = 20;

            var query = _context.InventoryMovements
                .Include(m => m.Product)
                .AsQueryable();

            if (productId.HasValue)
                query = query.Where(m => m.ProductId == productId);

            if (!string.IsNullOrEmpty(type))
                query = query.Where(m => m.Type == type);

            if (startDate.HasValue)
                query = query.Where(m => m.CreatedAt >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(m => m.CreatedAt <= endDate.Value.AddDays(1));

            var totalItems = await query.CountAsync();
            var movements = await query
                .OrderByDescending(m => m.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.ProductId = productId;
            ViewBag.Type = type;
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.Products = new SelectList(await _context.Products.Where(p => !p.IsDeleted).OrderBy(p => p.Name).ToListAsync(), "Id", "Name");

            return View(movements);
        }
    }
}   