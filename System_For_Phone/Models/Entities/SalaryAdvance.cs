namespace System_For_Phone.Models.Entities
{
    public class SalaryAdvance
    {
        [Key]
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
        public DateTime Date { get; set; } = DateTime.Now;
        public bool IsDeducted { get; set; } = false;
        public DateTime? DeductedAt { get; set; }
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }

        [ForeignKey("EmployeeId")]
        public Employee? Employee { get; set; }
    }
}
