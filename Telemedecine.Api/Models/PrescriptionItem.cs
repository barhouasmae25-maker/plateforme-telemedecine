
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.Models;

public class PrescriptionItem
{
    public int Id { get; set; }

    [Required]
    public int PrescriptionId { get; set; }

    public Prescription Prescription { get; set; } = null!;

    // Foreign Key vers le médicament
    [Required]
    public int MedicineId { get; set; }

    public Medicine Medicine { get; set; } = null!;

    [Required]
    [MaxLength(150)]
    public string MedicineName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Dosage { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Frequency { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Duration { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    [MaxLength(500)]
    public string? Instructions { get; set; }
}
