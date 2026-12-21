using CakeBake.Configurations;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace CakeBake.Helpers
{
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class AllowedImageAttribute : ValidationAttribute
    {
        protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
        {
            if (value != null && value is not IFormFile)
                return ValidationResult.Success;

            var options = validationContext.GetService(typeof(IOptions<ImageUploadSettings>))
                as IOptions<ImageUploadSettings>
                ?? throw new InvalidOperationException("Image upload settings are not registered.");

            var errorMessage = ImageFileValidator.Validate(value as IFormFile, options.Value);

            return errorMessage == null
                ? ValidationResult.Success
                : new ValidationResult(errorMessage);
        }
    }
}
