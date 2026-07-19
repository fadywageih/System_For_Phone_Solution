namespace System_For_Phone.Models.Entities
{
    public class ShopSettings
    {
        [Key]
        public int Id { get; set; }
        [Required, MaxLength(200)]
        public string ShopName { get; set; } = string.Empty;
        [Required, MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;
        [MaxLength(500)]
        public string? Address { get; set; }
        [MaxLength(10)]
        public string Currency { get; set; } = "EGP";
        [MaxLength(50)]
        public string? TaxNumber { get; set; }
        public bool IsSetupComplete { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }
}
