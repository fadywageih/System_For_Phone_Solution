namespace System_For_Phone.Models.Entities
{
    public class InvoiceItem
    {
        [Key]
        public int Id { get; set; }
        public int InvoiceId { get; set; }
        public int? ProductId { get; set; }
        [MaxLength(200)]
        public string? ProductName { get; set; }
        [MaxLength(200)]
        public string? VariantInfo { get; set; }
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal PurchasePriceSnapshot { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal SellingPriceSnapshot { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }

        [ForeignKey("InvoiceId")]
        public Invoice? Invoice { get; set; }
        [ForeignKey("ProductId")]
        public Product? Product { get; set; }
    }
}
