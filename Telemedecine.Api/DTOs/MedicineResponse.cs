
namespace Telemedecine.Api.DTOs;

public record MedicineResponse(
    int Id,
    string Name,
    string ActiveIngredient,
    string Dosage,
    string Form,
    string? Description,
    bool RequiresPrescription,
    DateTime CreatedAt
);
