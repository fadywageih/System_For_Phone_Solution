
namespace System_For_Phone.Models.Entities
{
    public class LoginLog
    {
        [Key]
        public int Id { get; set; }
        [MaxLength(100)]
        public string? UserId { get; set; }
        [MaxLength(100)]
        public string? Username { get; set; }
        [MaxLength(50)]
        public string? IPAddress { get; set; }
        public bool IsSuccess { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
