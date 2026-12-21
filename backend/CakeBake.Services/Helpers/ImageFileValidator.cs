using CakeBake.Configurations;
using Microsoft.AspNetCore.Http;

namespace CakeBake.Helpers
{
    public static class ImageFileValidator
    {
        private const string InvalidFormatMessage = "Only JPG, PNG or WEBP images are allowed.";

        public static string? Validate(IFormFile? file, ImageUploadSettings settings)
        {
            if (file == null)
                return null;

            if (file.Length == 0)
                return "The image file is empty.";

            if (file.Length > settings.MaxFileSizeBytes)
            {
                var maxFileSizeMb = settings.MaxFileSizeBytes / (1024 * 1024);
                return $"The image must be {maxFileSizeMb} MB or smaller.";
            }

            var extension = Path.GetExtension(file.FileName);

            if (settings.AllowedExtensions == null ||
                !settings.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                return InvalidFormatMessage;
            }

            if (!IsAllowedContentType(file.ContentType))
                return InvalidFormatMessage;

            using var stream = file.OpenReadStream();
            var initialPosition = stream.CanSeek ? stream.Position : 0;
            var header = new byte[12];
            var bytesRead = 0;

            while (bytesRead < header.Length)
            {
                var read = stream.Read(header, bytesRead, header.Length - bytesRead);

                if (read == 0)
                    break;

                bytesRead += read;
            }

            if (stream.CanSeek)
                stream.Position = initialPosition;

            var detectedFormat = DetectFormat(header, bytesRead);

            if (detectedFormat == null || !ExtensionMatchesFormat(extension, detectedFormat.Value))
                return "The file is not a valid image.";

            return null;
        }

        private static bool IsAllowedContentType(string? contentType)
        {
            return string.Equals(contentType, "image/jpeg", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(contentType, "image/webp", StringComparison.OrdinalIgnoreCase);
        }

        private static ImageFormat? DetectFormat(byte[] header, int bytesRead)
        {
            if (bytesRead >= 3 &&
                header[0] == 0xFF &&
                header[1] == 0xD8 &&
                header[2] == 0xFF)
            {
                return ImageFormat.Jpeg;
            }

            if (bytesRead >= 8 &&
                header[0] == 0x89 &&
                header[1] == 0x50 &&
                header[2] == 0x4E &&
                header[3] == 0x47 &&
                header[4] == 0x0D &&
                header[5] == 0x0A &&
                header[6] == 0x1A &&
                header[7] == 0x0A)
            {
                return ImageFormat.Png;
            }

            if (bytesRead >= 12 &&
                header[0] == 'R' &&
                header[1] == 'I' &&
                header[2] == 'F' &&
                header[3] == 'F' &&
                header[8] == 'W' &&
                header[9] == 'E' &&
                header[10] == 'B' &&
                header[11] == 'P')
            {
                return ImageFormat.Webp;
            }

            return null;
        }

        private static bool ExtensionMatchesFormat(string extension, ImageFormat format)
        {
            return format switch
            {
                ImageFormat.Jpeg => string.Equals(extension, ".jpg", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(extension, ".jpeg", StringComparison.OrdinalIgnoreCase),
                ImageFormat.Png => string.Equals(extension, ".png", StringComparison.OrdinalIgnoreCase),
                ImageFormat.Webp => string.Equals(extension, ".webp", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
        }

        private enum ImageFormat
        {
            Jpeg,
            Png,
            Webp
        }
    }
}
