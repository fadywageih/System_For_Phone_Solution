namespace System_For_Phone.Models.Entities
{
    public class DebtPayment
    {
        [Key]
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        [Required, MaxLength(20)]
        public string PaymentMethod { get; set; } = "Cash";
        public DateTime PaymentDate { get; set; } = DateTime.Now;
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("InvoiceId")]
        public Invoice? Invoice { get; set; }
    }
}
