namespace System_For_Phone.Models.ViewModels.Settings
{
    public class ShopSettingsViewModel
    {
        [Required(ErrorMessage = "اسم المحل مطلوب")]
        [MaxLength(200)]
        [Display(Name = "اسم المحل")]
        public string ShopName { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [MaxLength(20)]
        [Display(Name = "رقم الهاتف")]
        public string PhoneNumber { get; set; } = string.Empty;

        [MaxLength(500)]
        [Display(Name = "العنوان")]
        public string? Address { get; set; }

        [MaxLength(10)]
        [Display(Name = "العملة")]
        public string Currency { get; set; } = "EGP";

        [MaxLength(50)]
        [Display(Name = "الرقم الضريبي")]
        public string? TaxNumber { get; set; }

        public bool IsSetupComplete { get; set; }
    }
}
