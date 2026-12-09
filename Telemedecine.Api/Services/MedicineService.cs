
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class MedicineService : IMedicineService
{
    private readonly AppDbContext _db;

    public MedicineService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<MedicineResponse>> GetAllAsync()
    {
        var medicines = await _db.Medicines
            .OrderBy(m => m.Name)
            .ToListAsync();

        return medicines.Select(MapToResponse).ToList();
    }

    public async Task<MedicineResponse?> GetByIdAsync(int id)
    {
        var medicine = await _db.Medicines.FindAsync(id);

        return medicine is null ? null : MapToResponse(medicine);
    }

    public async Task<MedicineResponse> CreateAsync(
        CreateMedicineRequest request)
    {
        var medicine = new Medicine
        {
            Name = request.Name.Trim(),
            ActiveIngredient = request.ActiveIngredient.Trim(),
            Dosage = request.Dosage.Trim(),
            Form = request.Form.Trim(),
            Description = request.Description?.Trim(),
            RequiresPrescription = request.RequiresPrescription
        };

        _db.Medicines.Add(medicine);
        await _db.SaveChangesAsync();

        return MapToResponse(medicine);
    }

    public async Task<MedicineResponse?> UpdateAsync(
        int id,
        UpdateMedicineRequest request)
    {
        var medicine = await _db.Medicines.FindAsync(id);

        if (medicine is null)
            return null;

        medicine.Name = request.Name.Trim();
        medicine.ActiveIngredient = request.ActiveIngredient.Trim();
        medicine.Dosage = request.Dosage.Trim();
        medicine.Form = request.Form.Trim();
        medicine.Description = request.Description?.Trim();
        medicine.RequiresPrescription = request.RequiresPrescription;

        await _db.SaveChangesAsync();

        return MapToResponse(medicine);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var medicine = await _db.Medicines.FindAsync(id);

        if (medicine is null)
            return false;

        // On évite de supprimer un médicament déjà utilisé dans un stock.
        var isUsedInStock = await _db.PharmacyStocks
            .AnyAsync(s => s.MedicineId == id);

        if (isUsedInStock)
            throw new InvalidOperationException(
                "Impossible de supprimer ce médicament : il est utilisé dans un stock.");

        _db.Medicines.Remove(medicine);
        await _db.SaveChangesAsync();

        return true;
    }

    private static MedicineResponse MapToResponse(Medicine medicine)
    {
        return new MedicineResponse(
            medicine.Id,
            medicine.Name,
            medicine.ActiveIngredient,
            medicine.Dosage,
            medicine.Form,
            medicine.Description,
            medicine.RequiresPrescription,
            medicine.CreatedAt
        );
    }
}
