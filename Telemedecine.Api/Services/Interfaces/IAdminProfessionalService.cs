namespace Telemedecine.Api.Services.Interfaces;

public interface IAdminProfessionalService
{
    Task<(bool Success, int StatusCode, string Message, IEnumerable<string>? Errors)>
        ApproveProfessionalAsync(string userId);
}