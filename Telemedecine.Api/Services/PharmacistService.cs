
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class PharmacistService : IPharmacistService
{
    private readonly AppDbContext _db;

    public PharmacistService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<PharmacistProfileResponse?> GetProfileAsync(
        string userId)
    {
        var pharmacist = await _db.Pharmacists
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (pharmacist is null)
            return null;

        return MapToResponse(pharmacist);
    }

    public async Task<PharmacistProfileResponse?> UpdateProfileAsync(
        string userId,
        UpdatePharmacistProfileRequest request)
    {
        var pharmacist = await _db.Pharmacists
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (pharmacist is null)
            return null;

        pharmacist.PharmacyName = request.PharmacyName.Trim();
        pharmacist.PharmacyAddress = request.PharmacyAddress.Trim();
        pharmacist.City = request.City.Trim();

        await _db.SaveChangesAsync();

        return MapToResponse(pharmacist);
    }

    private static PharmacistProfileResponse MapToResponse(
        Models.Pharmacist pharmacist)
    {
        return new PharmacistProfileResponse(
            pharmacist.Id,
            pharmacist.UserId,
            pharmacist.User.FirstName,
            pharmacist.User.LastName,
            pharmacist.User.Email ?? string.Empty,
            pharmacist.User.PhoneNumber,
            pharmacist.PharmacyName,
            pharmacist.LicenseNumber,
            pharmacist.PharmacyAddress,
            pharmacist.City,
            pharmacist.CreatedAt
        );
    }
}
