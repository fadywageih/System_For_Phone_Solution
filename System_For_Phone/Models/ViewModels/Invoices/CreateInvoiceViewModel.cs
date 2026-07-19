namespace System_For_Phone.Models.ViewModels.Invoices
{
    public class CreateInvoiceViewModel
    {
        public int? CustomerId { get; set; }

        public List<InvoiceItemViewModel> Items { get; set; } = new List<InvoiceItemViewModel>();

        [Display(Name = "نوع الخصم")]
        public string? DiscountType { get; set; } 

        [Display(Name = "قيمة الخصم")]
        public decimal DiscountValue { get; set; }

        [Required(ErrorMessage = "طريقة الدفع مطلوبة")]
        [Display(Name = "طريقة الدفع")]
        public string PaymentMethod { get; set; } = "Cash"; 

        [Display(Name = "المبلغ المدفوع")]
        public decimal PaidAmount { get; set; }

        [Display(Name = "تاريخ الاستحقاق")]
        public DateTime? DueDate { get; set; }

        [Display(Name = "ملاحظات")]
        public string? Notes { get; set; }
    }

    public class InvoiceItemViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; } = 1;
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Subtotal => (UnitPrice * Quantity) - Discount;
        public int CurrentStock { get; set; }
    }
}
