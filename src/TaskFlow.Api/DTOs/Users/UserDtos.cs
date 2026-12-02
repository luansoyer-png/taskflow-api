using System.ComponentModel.DataAnnotations;

namespace TaskFlow.Api.DTOs.Users;

public sealed class CreateUserRequest
{
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Name must be between 2 and 120 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email format is invalid.")]
    [StringLength(180, ErrorMessage = "Email cannot exceed 180 characters.")]
    public string Email { get; set; } = string.Empty;
}

public sealed record UserResponse(
    Guid Id,
    string Name,
    string Email,
    DateTime CreatedAtUtc);
