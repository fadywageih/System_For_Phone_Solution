namespace System_For_Phone.Models.Entities
{
    public class ProductVariant
    {
        [Key]
        public int Id { get; set; }
        public int ProductId { get; set; }
        [Required, MaxLength(50)]
        public string VariantType { get; set; } = string.Empty; 
        [Required, MaxLength(100)]
        public string VariantValue { get; set; } = string.Empty; 
        [MaxLength(50)]
        public string? Barcode { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? PurchasePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? SellingPrice { get; set; }
        public int CurrentQuantity { get; set; }
        public bool IsDeleted { get; set; } = false;

        [ForeignKey("ProductId")]
        public Product? Product { get; set; }
    }
}
