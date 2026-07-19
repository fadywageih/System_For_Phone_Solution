using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System_For_Phone.Data;
using System_For_Phone.Filters;
using System_For_Phone.Models.Entities;
using System_For_Phone.Models.ViewModels.Products;

namespace System_For_Phone.Controllers
{
    [AuthorizeRole]
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Products
        [HttpGet]
        public async Task<IActionResult> Index(string? type, int? categoryId, bool lowStock = false, bool outOfStock = false, string? search = "", int page = 1)
        {
            int pageSize = 20;

            var query = _context.Products
                .Include(p => p.Category)
                .Include(p => p.StorageLocation)
                .Where(p => !p.IsDeleted);

            // Filters
            if (!string.IsNullOrEmpty(type))
                query = query.Where(p => p.ProductType == type);

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId);

            if (lowStock)
                query = query.Where(p => p.CurrentQuantity > 0 && p.CurrentQuantity <= p.ReorderLevel);

            if (outOfStock)
                query = query.Where(p => p.CurrentQuantity == 0);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(p => p.Name.Contains(search) || (p.Barcode != null && p.Barcode.Contains(search)) || (p.Imei != null && p.Imei.Contains(search)));

            var totalItems = await query.CountAsync();
            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Type = type;
            ViewBag.CategoryId = categoryId;
            ViewBag.LowStock = lowStock;
            ViewBag.OutOfStock = outOfStock;
            ViewBag.Search = search;
            ViewBag.Page = page;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.Categories = new SelectList(await _context.Categories.Where(c => !c.IsDeleted).ToListAsync(), "Id", "Name");

            return View(products);
        }

        // GET: /Products/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadDropdowns();
            return View(new CreateProductViewModel());
        }

        // POST: /Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateProductViewModel model)
        {
            // Custom validations
            if (model.ProductType == "Device" && string.IsNullOrEmpty(model.Imei))
                ModelState.AddModelError("Imei", "IMEI مطلوب للأجهزة");

            if (model.SellingPrice < model.PurchasePrice)
                ModelState.AddModelError("SellingPrice", "سعر البيع يجب أن يكون ≥ سعر الشراء");

            if (!string.IsNullOrEmpty(model.Barcode))
            {
                var barcodeExists = await _context.Products.AnyAsync(p => p.Barcode == model.Barcode && !p.IsDeleted);
                if (barcodeExists)
                    ModelState.AddModelError("Barcode", "الباركود موجود بالفعل");
            }

            if (!string.IsNullOrEmpty(model.Imei))
            {
                var imeiExists = await _context.Products.AnyAsync(p => p.Imei == model.Imei && !p.IsDeleted);
                if (imeiExists)
                    ModelState.AddModelError("Imei", "IMEI موجود بالفعل");
            }

            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return View(model);
            }

            // Upload image
            string? imagePath = null;
            if (model.Image != null && model.Image.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "products");
                Directory.CreateDirectory(uploadsFolder);
                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(model.Image.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.Image.CopyToAsync(stream);
                }
                imagePath = "/uploads/products/" + uniqueFileName;
            }

            var product = new Product
            {
                Name = model.Name,
                Barcode = model.Barcode,
                ProductType = model.ProductType,
                Imei = model.Imei,
                Condition = model.Condition,
                HasWarranty = model.HasWarranty,
                WarrantyDurationDays = model.HasWarranty ? model.WarrantyDurationDays : null,
                CategoryId = model.CategoryId,
                SupplierId = model.SupplierId,
                PurchasePrice = model.PurchasePrice,
                SellingPrice = model.SellingPrice,
                CurrentQuantity = model.InitialQuantity,
                ReorderLevel = model.ReorderLevel,
                StorageLocationId = model.StorageLocationId,
                ImagePath = imagePath,
                Notes = model.Notes,
                CreatedAt = DateTime.Now
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            // Inventory movement for initial quantity
            if (model.InitialQuantity > 0)
            {
                _context.InventoryMovements.Add(new InventoryMovement
                {
                    ProductId = product.Id,
                    Type = "اضافة",
                    Quantity = model.InitialQuantity,
                    UnitPrice = model.PurchasePrice,
                    TotalAmount = model.InitialQuantity * model.PurchasePrice,
                    Reason = "رصيد افتتاحي",
                    CreatedById = HttpContext.Session.GetString("UserId"),
                    CreatedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"تم إضافة المنتج: {product.Name} بنجاح";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Products/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Supplier)
                .Include(p => p.StorageLocation)
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
                return NotFound();

            // Recent inventory movements
            ViewBag.Movements = await _context.InventoryMovements
                .Where(m => m.ProductId == id)
                .OrderByDescending(m => m.CreatedAt)
                .Take(20)
                .ToListAsync();

            // Recent sales
            ViewBag.RecentSales = await _context.InvoiceItems
                .Include(i => i.Invoice)
                .Where(i => i.ProductId == id)
                .OrderByDescending(i => i.Invoice.CreatedAt)
                .Take(10)
                .ToListAsync();

            return View(product);
        }

        // GET: /Products/Edit/{id}
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null || product.IsDeleted)
                return NotFound();

            await LoadDropdowns();
            return View(product);
        }

        // POST: /Products/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product model, IFormFile? imageFile)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null || product.IsDeleted)
                return NotFound();

            if (model.SellingPrice < model.PurchasePrice)
                ModelState.AddModelError("SellingPrice", "سعر البيع يجب أن يكون ≥ سعر الشراء");

            if (!ModelState.IsValid)
            {
                await LoadDropdowns();
                return View(product);
            }

            // Upload new image
            if (imageFile != null && imageFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "products");
                Directory.CreateDirectory(uploadsFolder);
                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(stream);
                }

                // Delete old image
                if (!string.IsNullOrEmpty(product.ImagePath))
                {
                    var oldPath = Path.Combine(_env.WebRootPath, product.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                product.ImagePath = "/uploads/products/" + uniqueFileName;
            }

            product.Name = model.Name;
            product.Barcode = model.Barcode;
            product.Imei = model.Imei;
            product.Condition = model.Condition;
            product.HasWarranty = model.HasWarranty;
            product.WarrantyDurationDays = model.HasWarranty ? model.WarrantyDurationDays : null;
            product.CategoryId = model.CategoryId;
            product.SupplierId = model.SupplierId;
            product.PurchasePrice = model.PurchasePrice;
            product.SellingPrice = model.SellingPrice;
            product.ReorderLevel = model.ReorderLevel;
            product.StorageLocationId = model.StorageLocationId;
            product.Notes = model.Notes;
            product.UpdatedAt = DateTime.Now;

            _context.Products.Update(product);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم تحديث المنتج: {product.Name} بنجاح";
            return RedirectToAction(nameof(Details), new { id = product.Id });
        }

        // POST: /Products/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null || product.IsDeleted)
                return NotFound();

            // Check if product has sales
            var hasSales = await _context.InvoiceItems.AnyAsync(i => i.ProductId == id);
            if (hasSales)
            {
                TempData["ErrorMessage"] = "لا يمكن حذف المنتج - توجد فواتير مرتبطة به";
                return RedirectToAction(nameof(Details), new { id });
            }

            product.IsDeleted = true;
            product.DeletedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"تم حذف المنتج: {product.Name}";
            return RedirectToAction(nameof(Index));
        }

        // AJAX: /Products/ByBarcode?barcode=xxx
        [HttpGet]
        public async Task<IActionResult> ByBarcode(string barcode)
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
                productType = product.ProductType,
                sellingPrice = product.SellingPrice,
                currentQuantity = product.CurrentQuantity
            });
        }

        // AJAX: /Products/GetPriceInfo?id=1
        [HttpGet]
        public async Task<IActionResult> GetPriceInfo(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null || product.IsDeleted)
                return Json(new { found = false });

            return Json(new
            {
                found = true,
                purchasePrice = product.PurchasePrice,
                sellingPrice = product.SellingPrice,
                currentQuantity = product.CurrentQuantity
            });
        }

        private async Task LoadDropdowns()
        {
            ViewBag.Categories = new SelectList(await _context.Categories.Where(c => !c.IsDeleted).ToListAsync(), "Id", "Name");
            ViewBag.Suppliers = new SelectList(await _context.Suppliers.Where(s => !s.IsDeleted).ToListAsync(), "Id", "Name");
            ViewBag.StorageLocations = new SelectList(await _context.StorageLocations.Where(l => !l.IsDeleted).ToListAsync(), "Id", "Name");
        }
    }
}