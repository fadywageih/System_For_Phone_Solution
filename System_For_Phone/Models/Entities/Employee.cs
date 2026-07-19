namespace System_For_Phone.Models.Entities
{
    public class Employee
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;
        public decimal BaseSalary { get; set; }
        [MaxLength(500)]
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public ICollection<Salary> Salaries { get; set; } = new List<Salary>();
        public ICollection<SalaryAdvance> SalaryAdvances { get; set; } = new List<SalaryAdvance>();
    }
}
