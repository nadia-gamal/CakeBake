using CakeBake.Helpers;
using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace CakeBake.ViewModels.Customer
{
    public class EditProfileViewModel
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        public string? CurrentImage { get; set; }

        [AllowedImage]
        public IFormFile? Image { get; set; }

        [DataType(DataType.Password)]
        [StringLength(128)]
        public string? CurrentPassword { get; set; }

        [DataType(DataType.Password)]
        [StringLength(128)]
        [MinLength(6, ErrorMessage = "New password must be at least 6 characters.")]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [StringLength(128)]
        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string? ConfirmPassword { get; set; }
    }
}