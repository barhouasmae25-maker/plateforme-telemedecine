
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class PharmacistRegistrationService : IPharmacistRegistrationService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _db;

    public PharmacistRegistrationService(
        UserManager<AppUser> userManager,
        AppDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<(bool Succeeded, int StatusCode, string Message, object? Data)>
        RegisterAsync(PharmacistRegisterRequest request)
    {
        var email = request.Email.Trim();
        var licenseNumber = request.LicenseNumber.Trim();

        // 1. Vérifier l'email
        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            return (false, 409, "Cette adresse email est déjà utilisée.", null);
        }

        // 2. Vérifier le numéro de licence
        var licenseExists = await _db.Pharmacists
            .AnyAsync(p => p.LicenseNumber == licenseNumber);

        if (licenseExists)
        {
            return (false, 409, "Ce numéro de licence est déjà utilisé.", null);
        }

        // 3. Vérifier le rôle
        var roleExists = await _db.Roles
            .AnyAsync(r => r.Name == "PHARMACIEN");

        if (!roleExists)
        {
            return (false, 500, "Le rôle PHARMACIEN n'existe pas.", null);
        }

        await using var transaction =
            await _db.Database.BeginTransactionAsync();

        // 4. Créer le compte utilisateur
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            IsActive = true,
            IsProfessionalApproved = false,
            EmailConfirmed = false
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            await transaction.RollbackAsync();

            var errors = createResult.Errors
                .Select(e => e.Description)
                .ToArray();

            return (
                false,
                400,
                "Impossible de créer le compte pharmacien.",
                errors
            );
        }

        // 5. Attribuer le rôle PHARMACIEN
        var roleResult = await _userManager.AddToRoleAsync(
            user,
            "PHARMACIEN");

        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();

            return (
                false,
                500,
                "Impossible d'attribuer le rôle PHARMACIEN.",
                roleResult.Errors.Select(e => e.Description).ToArray()
            );
        }

        // 6. Créer le profil pharmacien
        var pharmacist = new Pharmacist
        {
            UserId = user.Id,
            PharmacyName = request.PharmacyName.Trim(),
            LicenseNumber = licenseNumber,
            PharmacyAddress = request.PharmacyAddress.Trim(),
            City = request.City.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Pharmacists.Add(pharmacist);

        try
        {
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();

            return (
                false,
                409,
                "Impossible d'enregistrer le profil pharmacien. " +
                "Vérifiez le numéro de licence.",
                null
            );
        }

        // 7. Réponse sans mot de passe
        var response = new
        {
            pharmacist.Id,
            UserId = user.Id,
            user.FirstName,
            user.LastName,
            Email = user.Email,
            pharmacist.PharmacyName,
            pharmacist.LicenseNumber,
            pharmacist.PharmacyAddress,
            pharmacist.City,
            user.IsProfessionalApproved,
            Message = "Votre demande d'inscription pharmacien a été envoyée. " +
                      "Elle sera examinée par l'administration."
        };

        return (
            true,
            201,
            "Demande d'inscription créée avec succès.",
            response
        );
    }
}
