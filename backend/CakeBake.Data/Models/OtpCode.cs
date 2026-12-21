using System.ComponentModel.DataAnnotations;
using CakeBake.Enums;

namespace CakeBake.Models
{
    public class OtpCode
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public OtpPurpose Purpose { get; set; }

        [Required]
        [StringLength(64)]
        public string CodeHash { get; set; } = string.Empty;

        [Required]
        public DateTime ExpireAt { get; set; }

        public bool IsUsed { get; set; } = false;

        [Required]
        public string UserId { get; set; } = string.Empty;

        // Navigation Property
        public ApplicationUser User { get; set; } = null!;
    }
}
