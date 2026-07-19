namespace System_For_Phone.Models.ViewModels.Inventory
{
    public class DeductStockViewModel
    {
        [Required(ErrorMessage = "المنتج مطلوب")]
        [Display(Name = "المنتج")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "الكمية مطلوبة")]
        [Range(1, int.MaxValue, ErrorMessage = "الكمية يجب أن تكون أكبر من صفر")]
        [Display(Name = "الكمية")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "السبب مطلوب")]
        [MaxLength(500)]
        [Display(Name = "السبب")]
        public string Reason { get; set; } = string.Empty;
    }
}
