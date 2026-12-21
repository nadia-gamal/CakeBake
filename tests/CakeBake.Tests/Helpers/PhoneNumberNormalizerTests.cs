using CakeBake.Services.Helpers;
using FluentAssertions;

namespace CakeBake.Tests.Helpers;

public class PhoneNumberNormalizerTests
{
    [Theory]
    [InlineData("010 1234-5678", "01012345678")]
    [InlineData("+20 (101) 234 5678", "+201012345678")]
    [InlineData(" 01012345678 ", "01012345678")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    public void Normalize_ReturnsExpectedDigits_ForFormattedInput(string input, string expected)
    {
        // Arrange
        // Act
        var actual = PhoneNumberNormalizer.Normalize(input);

        // Assert
        actual.Should().Be(expected);
    }

    [Theory]
    [InlineData("abc", false)]
    [InlineData("123", false)]
    [InlineData("1234567890123456", false)]
    [InlineData("+", false)]
    [InlineData("12345678", true)]
    [InlineData("123456789012345", true)]
    [InlineData("+12345678", true)]
    public void IsValid_ReturnsExpectedValue_ForNormalizedInput(string input, bool expected)
    {
        // Arrange
        // Act
        var actual = PhoneNumberNormalizer.IsValid(input);

        // Assert
        actual.Should().Be(expected);
    }
}
