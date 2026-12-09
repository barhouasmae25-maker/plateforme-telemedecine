
namespace Telemedecine.Api.DTOs;

public class PrescriptionResponse
{
    public int Id { get; set; }

    public int PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;

    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? ValidUntil { get; set; }

    public string Status { get; set; } = "ACTIVE";

    public DateTime? DispensedAt { get; set; }

    public int? DispensedByPharmacistId { get; set; }

    // Informations de signature numérique
    public bool IsSigned { get; set; }

    public DateTime? SignedAt { get; set; }

    public string? SignatureHash { get; set; }

    public string? SignatureAlgorithm { get; set; }

    public List<PrescriptionItemResponse> Items { get; set; }
        = new();
}

public class PrescriptionItemResponse
{
    public int Id { get; set; }

    public int MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Dosage { get; set; } = string.Empty;

    public string Frequency { get; set; } = string.Empty;

    public string Duration { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public string? Instructions { get; set; }
}
