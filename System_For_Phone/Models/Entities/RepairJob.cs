
namespace System_For_Phone.Models.Entities
{
    public class RepairJob
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(30)]
        public string TicketNumber { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        [Required, MaxLength(200)]
        public string DeviceModel { get; set; } = string.Empty;
        [MaxLength(50)]
        public string? Imei { get; set; }
        [MaxLength(500)]
        public string? FaultDescription { get; set; }
        [MaxLength(500)]
        public string? DiagnosisNotes { get; set; }
        [MaxLength(20)]
        public string Status { get; set; } = "Received";
        [Column(TypeName = "decimal(18,2)")]
        public decimal? EstimatedCost { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal? FinalCost { get; set; }
        public DateTime ReceivedDate { get; set; } = DateTime.Now;
        public DateTime? PromisedDate { get; set; }
        public DateTime? DeliveredDate { get; set; }
        public int WarrantyDays { get; set; } = 30;
        [MaxLength(500)]
        public string? Notes { get; set; }
        [MaxLength(100)]
        public string? CreatedById { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("CustomerId")]
        public Customer? Customer { get; set; }
        public ICollection<RepairJobItem> RepairJobItems { get; set; } = new List<RepairJobItem>();
    }
}
