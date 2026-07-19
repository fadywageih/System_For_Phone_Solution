namespace System_For_Phone.Models.ViewModels.Inventory
{
    public class AddStockViewModel
    {
        [Required(ErrorMessage = "المنتج مطلوب")]
        [Display(Name = "المنتج")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "الكمية مطلوبة")]
        [Range(1, int.MaxValue, ErrorMessage = "الكمية يجب أن تكون أكبر من صفر")]
        [Display(Name = "الكمية")]
        public int Quantity { get; set; }

        [Display(Name = "المورد")]
        public int? SupplierId { get; set; }

        [Display(Name = "سعر الشراء الجديد (اختياري)")]
        public decimal? PurchasePrice { get; set; }

        [MaxLength(200)]
        [Display(Name = "السبب")]
        public string? Reason { get; set; } = "توريد من المورد";

        [MaxLength(500)]
        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }
    }
}
