namespace System_For_Phone.Models.ViewModels.Products
{
    public class CreateProductViewModel
    {
        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        [MaxLength(200)]
        [Display(Name = "اسم المنتج")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        [Display(Name = "الباركود")]
        public string? Barcode { get; set; }

        [Required(ErrorMessage = "نوع المنتج مطلوب")]
        [Display(Name = "النوع")]
        public string ProductType { get; set; } = "Accessory"; 

        [MaxLength(50)]
        [Display(Name = "IMEI / Serial Number")]
        public string? Imei { get; set; }

        [Display(Name = "الحالة")]
        public string? Condition { get; set; }

        [Display(Name = "المنتج عليه ضمان؟")]
        public bool HasWarranty { get; set; } = false;

        [Display(Name = "مدة الضمان (أيام)")]
        public int? WarrantyDurationDays { get; set; }

        [Required(ErrorMessage = "التصنيف مطلوب")]
        [Display(Name = "التصنيف")]
        public int CategoryId { get; set; }

        [Display(Name = "المورد")]
        public int? SupplierId { get; set; }

        [Required(ErrorMessage = "سعر الشراء مطلوب")]
        [Display(Name = "سعر الشراء")]
        public decimal PurchasePrice { get; set; }

        [Required(ErrorMessage = "سعر البيع مطلوب")]
        [Display(Name = "سعر البيع")]
        public decimal SellingPrice { get; set; }

        [Required(ErrorMessage = "الكمية مطلوبة")]
        [Display(Name = "الكمية الافتتاحية")]
        public int InitialQuantity { get; set; }

        [Required(ErrorMessage = "حد إعادة الطلب مطلوب")]
        [Display(Name = "حد إعادة الطلب")]
        public int ReorderLevel { get; set; } = 5;

        [Required(ErrorMessage = "مكان التخزين مطلوب")]
        [Display(Name = "مكان التخزين")]
        public int StorageLocationId { get; set; }

        [Display(Name = "صورة المنتج")]
        public IFormFile? Image { get; set; }

        [MaxLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }
    }
}
