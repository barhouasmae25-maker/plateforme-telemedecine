
using Telemedecine.Api.DTOs;

namespace Telemedecine.Api.Services.Interfaces;

public interface IPharmacistRegistrationService
{
    Task<(bool Succeeded, int StatusCode, string Message, object? Data)>
        RegisterAsync(PharmacistRegisterRequest request);
}
