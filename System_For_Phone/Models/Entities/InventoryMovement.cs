namespace System_For_Phone.Models.Entities
{
    public class InventoryMovement
    {
        [Key]
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int? VariantId { get; set; }
        [Required, MaxLength(50)]
        public string Type { get; set; } = string.Empty;
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? UnitPrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? TotalAmount { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }
        [MaxLength(200)]
        public string? Reference { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("ProductId")]
        public Product? Product { get; set; }
    }
}
