namespace System_For_Phone.Models.Entities
{
    public class RepairJobItem
    {
        [Key]
        public int Id { get; set; }
        public int RepairJobId { get; set; }
        public int? ProductId { get; set; }
        public int Quantity { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Subtotal { get; set; }

        [ForeignKey("RepairJobId")]
        public RepairJob? RepairJob { get; set; }
        [ForeignKey("ProductId")]
        public Product? Product { get; set; }
    }
}
