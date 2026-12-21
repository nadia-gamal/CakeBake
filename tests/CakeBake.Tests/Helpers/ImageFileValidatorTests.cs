using CakeBake.Configurations;
using CakeBake.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace CakeBake.Tests.Helpers;

public class ImageFileValidatorTests
{
    private static readonly ImageUploadSettings Settings = new()
    {
        MaxFileSizeBytes = 16,
        AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"]
    };

    [Fact]
    public void Validate_ReturnsValid_WhenFileIsNull()
    {
        // Arrange
        // Act
        var result = ImageFileValidator.Validate(null, Settings);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_RejectsEmptyFile_WhenLengthIsZero()
    {
        // Arrange
        var file = File("empty.jpg", "image/jpeg", []);

        // Act
        var result = ImageFileValidator.Validate(file, Settings);

        // Assert
        result.Should().Be("The image file is empty.");
    }

    [Fact]
    public void Validate_RejectsOversizedFile_WhenLengthExceedsLimit()
    {
        // Arrange
        var file = File("large.jpg", "image/jpeg", Enumerable.Repeat((byte)0, 17).ToArray());

        // Act
        var result = ImageFileValidator.Validate(file, Settings);

        // Assert
        result.Should().Be("The image must be 0 MB or smaller.");
    }

    [Theory]
    [InlineData("a.gif", "image/gif")]
    [InlineData("a.svg", "image/svg+xml")]
    [InlineData("a.exe", "application/octet-stream")]
    [InlineData("a.jpg", "text/plain")]
    public void Validate_RejectsDisallowedType_WhenExtensionOrContentTypeIsUnsupported(string name, string contentType)
    {
        // Arrange
        var file = File(name, contentType, [0xFF, 0xD8, 0xFF]);

        // Act
        var result = ImageFileValidator.Validate(file, Settings);

        // Assert
        result.Should().Be("Only JPG, PNG or WEBP images are allowed.");
    }

    [Fact]
    public void Validate_RejectsTextRenamedAsJpeg_WhenMagicBytesAreInvalid()
    {
        // Arrange
        var file = File("text.jpg", "image/jpeg", "not an image"u8.ToArray());

        // Act
        var result = ImageFileValidator.Validate(file, Settings);

        // Assert
        result.Should().Be("The file is not a valid image.");
    }

    [Theory]
    [InlineData("photo.jpg", "image/jpeg", "FFD8FF")]
    [InlineData("photo.png", "image/png", "89504E470D0A1A0A")]
    [InlineData("photo.webp", "image/webp", "524946460000000057454250")]
    public void Validate_AcceptsSupportedImage_WhenMagicBytesMatch(string name, string contentType, string hex)
    {
        // Arrange
        var file = File(name, contentType, Convert.FromHexString(hex));

        // Act
        var result = ImageFileValidator.Validate(file, Settings);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void Validate_RejectsMismatchedExtension_WhenPngUsesJpegName()
    {
        // Arrange
        var file = File("photo.jpg", "image/jpeg", Convert.FromHexString("89504E470D0A1A0A"));

        // Act
        var result = ImageFileValidator.Validate(file, Settings);

        // Assert
        result.Should().Be("The file is not a valid image.");
    }

    private static IFormFile File(string name, string contentType, byte[] bytes) =>
        new FormFile(new MemoryStream(bytes), 0, bytes.Length, "Image", name)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
}
