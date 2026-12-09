
using Telemedecine.Api.DTOs;

namespace Telemedecine.Api.Services.Interfaces;

public interface IPharmacyStockService
{
    // Consulter tout le stock du pharmacien
    Task<List<StockResponse>> GetMyStockAsync();

    // Consulter uniquement les stocks faibles
    Task<List<StockResponse>> GetLowStockAsync();

    // Consulter un produit par son ID
    Task<StockResponse?> GetByIdAsync(int id);

    // Ajouter un médicament au stock
    Task<StockResponse> AddToStockAsync(CreateStockRequest request);

    // Modifier un produit du stock
    Task<StockResponse?> UpdateStockAsync(
        int id,
        CreateStockRequest request);

    // Supprimer un produit du stock
    Task<bool> DeleteStockAsync(int id);
}
