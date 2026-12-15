using Microsoft.AspNetCore.Identity;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class AdminProfessionalService : IAdminProfessionalService
{
    private readonly UserManager<AppUser> _userManager;

    public AdminProfessionalService(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    public async Task<(
        bool Success,
        int StatusCode,
        string Message,
        IEnumerable<string>? Errors)>
        ApproveProfessionalAsync(string userId)
    {
        // 1. Vérifier si l'utilisateur existe
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
        {
            return (
                false,
                404,
                "Utilisateur introuvable.",
                null
            );
        }

        // 2. Vérifier le rôle professionnel
        var roles = await _userManager.GetRolesAsync(user);

        var isProfessional =
            roles.Contains("MEDECIN") ||
            roles.Contains("PHARMACIEN");

        if (!isProfessional)
        {
            return (
                false,
                400,
                "Ce compte n'est pas un compte professionnel.",
                null
            );
        }

        // 3. Vérifier si le compte est actif
        if (!user.IsActive)
        {
            return (
                false,
                400,
                "Impossible d'approuver un compte désactivé.",
                null
            );
        }

        // 4. Vérifier si le compte est déjà approuvé
        if (user.IsProfessionalApproved)
        {
            return (
                false,
                409,
                "Ce compte professionnel est déjà approuvé.",
                null
            );
        }

        // 5. Approuver le professionnel
        user.IsProfessionalApproved = true;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return (
                false,
                400,
                "Impossible d'approuver ce compte.",
                result.Errors.Select(error => error.Description).ToList()
            );
        }

        return (
            true,
            200,
            "Compte professionnel approuvé avec succès.",
            null
        );
    }
}