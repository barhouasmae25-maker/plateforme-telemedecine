
namespace Telemedecine.Api.DTOs;

public record PharmacistProfileResponse(
    int Id,
    string UserId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string PharmacyName,
    string LicenseNumber,
    string PharmacyAddress,
    string City,
    DateTime CreatedAt
);
