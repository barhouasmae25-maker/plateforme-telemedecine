
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.DTOs;

public class CreateStockRequest
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Le médicament est obligatoire.")]
    public int MedicineId { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "La quantité doit être positive ou égale à zéro.")]
    public int Quantity { get; set; }

    [Range(0, 999999,
        ErrorMessage = "Le prix doit être positif ou égal à zéro.")]
    public decimal UnitPrice { get; set; }

    [Range(0, int.MaxValue,
        ErrorMessage = "Le seuil minimum doit être positif ou égal à zéro.")]
    public int MinimumStock { get; set; } = 5;
}
