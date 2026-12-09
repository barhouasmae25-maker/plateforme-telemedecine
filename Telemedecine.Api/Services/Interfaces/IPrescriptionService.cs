
using Telemedecine.Api.DTOs;

namespace Telemedecine.Api.Services.Interfaces;

public interface IPrescriptionService
{
    // Création d'une ordonnance par le médecin
    Task<PrescriptionResponse> CreateAsync(
        CreatePrescriptionRequest request,
        string doctorUserId);

    // Ordonnances du médecin connecté
    Task<List<PrescriptionResponse>> GetByDoctorAsync(
        string doctorUserId);

    // Ordonnances du patient connecté
    Task<List<PrescriptionResponse>> GetByPatientAsync(
        string patientUserId);

    // Ordonnances accessibles au pharmacien
    Task<List<PrescriptionResponse>> GetForPharmacistAsync();

    // Délivrance d'une ordonnance
    Task<PrescriptionResponse> DispenseAsync(
        int prescriptionId,
        string pharmacistUserId);

    // Historique des délivrances du pharmacien
    Task<List<PrescriptionResponse>> GetDispensingHistoryAsync(
        string pharmacistUserId);

    // Détail d'une délivrance précise
    Task<PrescriptionResponse?> GetDispensingDetailsAsync(
        int prescriptionId,
        string pharmacistUserId);

    // Signature numérique de l'ordonnance
    Task<PrescriptionResponse> SignAsync(
        int prescriptionId,
        string doctorUserId);

    // Vérification de la signature numérique
    Task<bool> VerifySignatureAsync(
        int prescriptionId);

    // Génération PDF de l'ordonnance du patient connecté
    Task<byte[]?> GeneratePrescriptionPdfAsync(
        int prescriptionId,
        string patientUserId);
}
