using System.ComponentModel.DataAnnotations;
using CakeBake.Enums;

namespace CakeBake.Contracts;
public sealed record MessageResponse(string Message);

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 6)]
    public string Password { get; init; } = string.Empty;

    public bool RememberMe { get; init; }
}

public sealed class RegisterRequest
{
    [Required]
    [StringLength(100)]
    public string FullName { get; init; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 6)]
    public string Password { get; init; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string ConfirmPassword { get; init; } = string.Empty;
}

public sealed class OtpRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^[0-9]{6}$")]
    public string Otp { get; init; } = string.Empty;
}

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^[0-9]{6}$")]
    public string Otp { get; init; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 6)]
    public string NewPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(128)]
    public string ConfirmPassword { get; init; } = string.Empty;
}

public sealed class CartMutationRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    public int Quantity { get; init; } = 1;
}

public sealed class CartChangeRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    public int Change { get; init; }
}

public sealed class CartUpdateRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; init; }

    public int Quantity { get; init; }
}

public sealed class CheckoutRequest
{
    [Required]
    [StringLength(250)]
    public string DeliveryAddress { get; init; } = string.Empty;

    [Required]
    [StringLength(40)]
    public string PhoneNumber { get; init; } = string.Empty;

    [StringLength(500)]
    public string? Notes { get; init; }
}

public sealed record UpdateOrderStatusRequest(OrderStatus Status);
