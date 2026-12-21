using CakeBake.Common;
using FluentAssertions;

namespace CakeBake.Tests.Helpers;

public class ResultTests
{
    [Fact]
    public void Success_ReturnsSuccessfulResult_WhenCreated()
    {
        // Arrange
        // Act
        var result = Result.Success();

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Failure_PreservesError_WhenCreated()
    {
        // Arrange
        var expected = new Error("invalid", "Invalid input", ErrorType.Validation);

        // Act
        var result = Result.Failure(expected);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(expected);
    }

    [Fact]
    public void Value_ReturnsPayload_WhenSuccessful()
    {
        // Arrange
        var result = Result<string>.Success("value");

        // Act
        var actual = result.Value;

        // Assert
        actual.Should().Be("value");
    }

    [Fact]
    public void Value_ThrowsInvalidOperationException_WhenFailed()
    {
        // Arrange
        var result = Result<string>.Failure(new Error("failed", "Failed", ErrorType.Failure));

        // Act
        var action = () => result.Value;

        // Assert
        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Failure_PreservesErrorType_WhenGenericResultCreated()
    {
        // Arrange
        var error = new Error("conflict", "Conflict", ErrorType.Conflict);

        // Act
        var result = Result<int>.Failure(error);

        // Assert
        result.Error!.Type.Should().Be(ErrorType.Conflict);
    }
}
