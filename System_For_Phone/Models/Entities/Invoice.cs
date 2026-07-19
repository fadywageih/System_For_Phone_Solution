namespace System_For_Phone.Models.Entities
{
    public class Invoice
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(30)]
        public string InvoiceNumber { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        [MaxLength(20)]
        public string Type { get; set; } = "Sale"; 
        [MaxLength(20)]
        public string? DiscountType { get; set; } 
        [Column(TypeName = "decimal(18,2)")]
        public decimal DiscountValue { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Profit { get; set; }
        [Required, MaxLength(20)]
        public string PaymentMethod { get; set; } = "Cash"; 
        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingAmount { get; set; }
        public DateTime? DueDate { get; set; }
        [MaxLength(20)]
        public string PaymentStatus { get; set; } = "Paid"; 
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }
        public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
        public ICollection<DebtPayment> DebtPayments { get; set; } = new List<DebtPayment>();
    }
}
