namespace System_For_Phone.Models.Entities
{
    public class Product
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        [MaxLength(50)]
        public string? Barcode { get; set; }
        [Required, MaxLength(20)]
        public string ProductType { get; set; } = "Accessory"; 
        [MaxLength(50)]
        public string? Imei { get; set; }
        [MaxLength(20)]
        public string? Condition { get; set; }
        public bool HasWarranty { get; set; } = false;
        public int? WarrantyDurationDays { get; set; }
        public int CategoryId { get; set; }
        public int? SupplierId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal PurchasePrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal SellingPrice { get; set; }
        public int CurrentQuantity { get; set; }
        public int ReorderLevel { get; set; } = 5;
        public int StorageLocationId { get; set; }
        [MaxLength(500)]
        public string? ImagePath { get; set; }
        [MaxLength(500)]
        public string? Notes { get; set; }
        public bool IsDeleted { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? DeletedAt { get; set; }

        [ForeignKey("CategoryId")]
        public Category? Category { get; set; }
        [ForeignKey("SupplierId")]
        public Supplier? Supplier { get; set; }
        [ForeignKey("StorageLocationId")]
        public StorageLocation? StorageLocation { get; set; }
        public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
        public ICollection<InventoryMovement> InventoryMovements { get; set; } = new List<InventoryMovement>();
        public ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
    }
}
