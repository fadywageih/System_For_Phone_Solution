namespace System_For_Phone.Models.Entities
{
    public class SupplierDebt
    {
        [Key]
        public int Id { get; set; }
        public int SupplierId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal RemainingAmount { get; set; }
        public DateTime DueDate { get; set; }
        [MaxLength(20)]
        public string Status { get; set; } = "Unpaid";
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("SupplierId")]
        public Supplier? Supplier { get; set; }
        public ICollection<SupplierDebtPayment> SupplierDebtPayments { get; set; } = new List<SupplierDebtPayment>();
    }
}
