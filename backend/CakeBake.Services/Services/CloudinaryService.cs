using CakeBake.Configurations;
using CakeBake.Exceptions;
using CakeBake.Helpers;
using CakeBake.Interfaces;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CakeBake.Services
{
    public class CloudinaryService : ICloudinaryService
    {
        private readonly Cloudinary _cloudinary;
        private readonly ImageUploadSettings _imageUploadSettings;
        private readonly ILogger<CloudinaryService> _logger;

        public CloudinaryService(
            IOptions<CloudinarySettings> options,
            IOptions<ImageUploadSettings> imageUploadOptions,
            ILogger<CloudinaryService> logger)
        {
            var settings = options.Value;
            _imageUploadSettings = imageUploadOptions.Value;
            _logger = logger;

            var account = new Account(
                settings.CloudName,
                settings.ApiKey,
                settings.ApiSecret);

            _cloudinary = new Cloudinary(account);

            _cloudinary.Api.Secure = true;
        }

        public async Task<string?> UploadImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return null;

            var validationError = ImageFileValidator.Validate(file, _imageUploadSettings);

            if (validationError != null)
                throw new ArgumentException(validationError, nameof(file));

            var extension = Path.GetExtension(file.FileName);

            await using var stream = file.OpenReadStream();

            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription($"{Guid.NewGuid():N}{extension}", stream),
                UseFilename = false,
                UniqueFilename = true,
                Folder = "CakeBake/Products"
            };

            try
            {
                var result = await _cloudinary.UploadAsync(uploadParams);

                if (result.Error != null || result.SecureUrl == null)
                {
                    throw new ImageUploadFailedException("Cloudinary did not return a secure image URL.");
                }

                return result.SecureUrl.ToString();
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Cloudinary image upload failed");
                throw;
            }
        }
    }
}