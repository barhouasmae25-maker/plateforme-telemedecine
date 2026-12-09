
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.Models;

public class PharmacyStock
{
    public int Id { get; set; }

    [Required]
    public int PharmacistId { get; set; }

    public Pharmacist Pharmacist { get; set; } = null!;

    [Required]
    public int MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    [Range(0, int.MaxValue)]
    public int Quantity { get; set; }

    [Range(0, 999999)]
    public decimal UnitPrice { get; set; }

    [Range(0, int.MaxValue)]
    public int MinimumStock { get; set; } = 5;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
