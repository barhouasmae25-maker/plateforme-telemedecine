
using Telemedecine.Api.DTOs;

namespace Telemedecine.Api.Services.Interfaces;

public interface IPharmacistService
{
    Task<PharmacistProfileResponse?> GetProfileAsync(string userId);

    Task<PharmacistProfileResponse?> UpdateProfileAsync(
        string userId,
        UpdatePharmacistProfileRequest request
    );
}
