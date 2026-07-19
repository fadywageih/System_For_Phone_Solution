namespace System_For_Phone.Models.ViewModels.Inventory
{
    public class ReturnToSupplierViewModel
    {
        [Required(ErrorMessage = "المنتج مطلوب")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "الكمية مطلوبة")]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "المورد مطلوب")]
        public int SupplierId { get; set; }

        [Required(ErrorMessage = "السبب مطلوب")]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}
