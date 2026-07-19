namespace System_For_Phone.Models.Entities
{
    public class Salary
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public DateTime Month { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal BaseSalary { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Deductions { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Advances { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal NetSalary { get; set; }
        public DateTime PaymentDate { get; set; }
        public int? ExpenseId { get; set; }
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }

        [ForeignKey("ExpenseId")]
        public Expense? Expense { get; set; }
    }
}
