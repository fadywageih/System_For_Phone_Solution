namespace System_For_Phone.Models.ViewModels.Debts
{
    public class DebtPaymentViewModel
    {
        [Required(ErrorMessage = "الفاتورة مطلوبة")]
        public int InvoiceId { get; set; }

        [Required(ErrorMessage = "المبلغ مطلوب")]
        [Range(0.01, double.MaxValue, ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "طريقة الدفع مطلوبة")]
        public string PaymentMethod { get; set; } = "Cash";

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        public string? Notes { get; set; }
    }

    public class SupplierDebtViewModel
    {
        [Required(ErrorMessage = "المورد مطلوب")]
        public int SupplierId { get; set; }

        [Required(ErrorMessage = "المبلغ مطلوب")]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        [Required(ErrorMessage = "تاريخ الاستحقاق مطلوب")]
        public DateTime DueDate { get; set; } = DateTime.Now.AddDays(30);

        public string? Notes { get; set; }
    }

    public class SupplierDebtPaymentViewModel
    {
        [Required]
        public int SupplierDebtId { get; set; }

        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        [Required]
        public string PaymentMethod { get; set; } = "Cash";

        public DateTime PaymentDate { get; set; } = DateTime.Now;

        public string? Notes { get; set; }
    }
}
