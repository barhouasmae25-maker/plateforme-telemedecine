
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class PharmacyStockService : IPharmacyStockService
{
    private readonly AppDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PharmacyStockService(
        AppDbContext db,
        IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetCurrentUserId()
    {
        return _httpContextAccessor.HttpContext?
            .User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "Utilisateur non authentifié.");
    }

    private async Task<int> GetCurrentPharmacistIdAsync()
    {
        var userId = GetCurrentUserId();

        var pharmacist = await _db.Pharmacists
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (pharmacist is null)
            throw new InvalidOperationException(
                "Profil pharmacien introuvable.");

        return pharmacist.Id;
    }

    // GET : tout le stock du pharmacien
    public async Task<List<StockResponse>> GetMyStockAsync()
    {
        var pharmacistId = await GetCurrentPharmacistIdAsync();

        var stocks = await _db.PharmacyStocks
            .AsNoTracking()
            .Include(s => s.Medicine)
            .Where(s => s.PharmacistId == pharmacistId)
            .OrderBy(s => s.Medicine.Name)
            .ToListAsync();

        return stocks.Select(MapToResponse).ToList();
    }

    // GET : uniquement les médicaments avec un stock faible
    public async Task<List<StockResponse>> GetLowStockAsync()
    {
        var pharmacistId = await GetCurrentPharmacistIdAsync();

        var stocks = await _db.PharmacyStocks
            .AsNoTracking()
            .Include(s => s.Medicine)
            .Where(s =>
                s.PharmacistId == pharmacistId &&
                s.Quantity <= s.MinimumStock)
            .OrderBy(s => s.Quantity)
            .ThenBy(s => s.Medicine.Name)
            .ToListAsync();

        return stocks.Select(MapToResponse).ToList();
    }

    // GET : un produit par ID
    public async Task<StockResponse?> GetByIdAsync(int id)
    {
        var pharmacistId = await GetCurrentPharmacistIdAsync();

        var stock = await _db.PharmacyStocks
            .AsNoTracking()
            .Include(s => s.Medicine)
            .FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.PharmacistId == pharmacistId);

        return stock is null ? null : MapToResponse(stock);
    }

    // POST : ajouter un médicament au stock
    public async Task<StockResponse> AddToStockAsync(
        CreateStockRequest request)
    {
        var pharmacistId = await GetCurrentPharmacistIdAsync();

        var medicine = await _db.Medicines
            .FindAsync(request.MedicineId);

        if (medicine is null)
            throw new KeyNotFoundException(
                "Médicament introuvable.");

        var existingStock = await _db.PharmacyStocks
            .FirstOrDefaultAsync(s =>
                s.PharmacistId == pharmacistId &&
                s.MedicineId == request.MedicineId);

        if (existingStock is not null)
            throw new InvalidOperationException(
                "Ce médicament existe déjà dans votre stock. Utilisez la modification.");

        var stock = new PharmacyStock
        {
            PharmacistId = pharmacistId,
            MedicineId = request.MedicineId,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            MinimumStock = request.MinimumStock,
            UpdatedAt = DateTime.UtcNow
        };

        _db.PharmacyStocks.Add(stock);

        await _db.SaveChangesAsync();

        await _db.Entry(stock)
            .Reference(s => s.Medicine)
            .LoadAsync();

        return MapToResponse(stock);
    }

    // PUT : modifier un produit du stock
    public async Task<StockResponse?> UpdateStockAsync(
        int id,
        CreateStockRequest request)
    {
        var pharmacistId = await GetCurrentPharmacistIdAsync();

        var stock = await _db.PharmacyStocks
            .Include(s => s.Medicine)
            .FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.PharmacistId == pharmacistId);

        if (stock is null)
            return null;

        if (stock.MedicineId != request.MedicineId)
        {
            var medicine = await _db.Medicines
                .FindAsync(request.MedicineId);

            if (medicine is null)
                throw new KeyNotFoundException(
                    "Médicament introuvable.");

            var duplicate = await _db.PharmacyStocks.AnyAsync(s =>
                s.PharmacistId == pharmacistId &&
                s.MedicineId == request.MedicineId &&
                s.Id != id);

            if (duplicate)
                throw new InvalidOperationException(
                    "Ce médicament existe déjà dans votre stock.");

            stock.MedicineId = request.MedicineId;
            stock.Medicine = medicine;
        }

        stock.Quantity = request.Quantity;
        stock.UnitPrice = request.UnitPrice;
        stock.MinimumStock = request.MinimumStock;
        stock.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return MapToResponse(stock);
    }

    // DELETE : supprimer un produit du stock
    public async Task<bool> DeleteStockAsync(int id)
    {
        var pharmacistId = await GetCurrentPharmacistIdAsync();

        var stock = await _db.PharmacyStocks
            .FirstOrDefaultAsync(s =>
                s.Id == id &&
                s.PharmacistId == pharmacistId);

        if (stock is null)
            return false;

        _db.PharmacyStocks.Remove(stock);

        await _db.SaveChangesAsync();

        return true;
    }

    // Conversion Entity vers DTO
    private static StockResponse MapToResponse(
        PharmacyStock stock)
    {
        return new StockResponse(
            stock.Id,
            stock.MedicineId,
            stock.Medicine.Name,
            stock.Medicine.ActiveIngredient,
            stock.Medicine.Dosage,
            stock.Quantity,
            stock.UnitPrice,
            stock.MinimumStock,
            stock.Quantity <= stock.MinimumStock,
            stock.Quantity > 0,
            stock.UpdatedAt
        );
    }
}
