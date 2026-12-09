
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.DTOs;

public class CreatePrescriptionRequest
{
    [Required]
    public int PatientId { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public DateTime? ValidUntil { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreatePrescriptionItemRequest> Items { get; set; } = new();
}

public class CreatePrescriptionItemRequest
{
    [Range(1, int.MaxValue)]
    public int MedicineId { get; set; }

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
