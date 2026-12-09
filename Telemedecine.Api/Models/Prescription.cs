
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.Models;

public class Prescription
{
    public int Id { get; set; }

    [Required]
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    [Required]
    public int DoctorId { get; set; }
    public Doctor Doctor { get; set; } = null!;

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ValidUntil { get; set; }

    [MaxLength(30)]
    public string Status { get; set; } = "ACTIVE";

    // Informations sur la délivrance
    public DateTime? DispensedAt { get; set; }

    public int? DispensedByPharmacistId { get; set; }
    public Pharmacist? DispensedByPharmacist { get; set; }

    // Signature numérique
    public bool IsSigned { get; set; } = false;

    public DateTime? SignedAt { get; set; }

    [MaxLength(64)]
    public string? SignatureHash { get; set; }

    [MaxLength(100)]
    public string? SignatureAlgorithm { get; set; }

    public string? SignatureValue { get; set; }

    public string? SignedPayload { get; set; }

    public ICollection<PrescriptionItem> Items { get; set; }
        = new List<PrescriptionItem>();

    public PrescriptionDispensing? Dispensing { get; set; }
}
