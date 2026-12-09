
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.DTOs;

public record PharmacistRegisterRequest(
    [Required, MaxLength(100)]
    string FirstName,

    [Required, MaxLength(100)]
    string LastName,

    [Required, EmailAddress]
    string Email,

    [Required, MinLength(8), MaxLength(128)]
    string Password,

    string? PhoneNumber,

    [Required, MaxLength(150)]
    string PharmacyName,

    [Required, MaxLength(100)]
    string LicenseNumber,

    [Required, MaxLength(250)]
    string PharmacyAddress,

    [Required, MaxLength(100)]
    string City
);
