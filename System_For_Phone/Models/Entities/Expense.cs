namespace System_For_Phone.Models.Entities
{
    public class Expense
    {
        [Key]
        public int Id { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        public int CategoryId { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("CategoryId")]
        public ExpenseCategory? Category { get; set; }
    }
}
