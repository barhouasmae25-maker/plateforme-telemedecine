
namespace Telemedecine.Api.DTOs;

public record StockResponse(
    int Id,
    int MedicineId,
    string MedicineName,
    string ActiveIngredient,
    string Dosage,
    int Quantity,
    decimal UnitPrice,
    int MinimumStock,
    bool IsLowStock,
    bool IsAvailable,
    DateTime UpdatedAt
);

