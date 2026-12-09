
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.Models;

public class PrescriptionDispensing
{
    public int Id { get; set; }

    [Required]
    public int PrescriptionId { get; set; }
    public Prescription Prescription { get; set; } = null!;

    [Required]
    public int PharmacistId { get; set; }
    public Pharmacist Pharmacist { get; set; } = null!;

    public DateTime DispensedAt { get; set; } = DateTime.UtcNow;
}
