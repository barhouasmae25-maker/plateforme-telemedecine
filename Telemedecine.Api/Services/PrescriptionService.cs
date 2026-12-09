
using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QRCoder;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class PrescriptionService : IPrescriptionService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IConfiguration _configuration;

    public PrescriptionService(
        AppDbContext context,
        INotificationService notificationService,
        IConfiguration configuration)
    {
        _context = context;
        _notificationService = notificationService;
        _configuration = configuration;
    }

    // =====================================================
    // CREATION D'UNE ORDONNANCE
    // =====================================================
    public async Task<PrescriptionResponse> CreateAsync(
        CreatePrescriptionRequest request,
        string doctorUserId)
    {
        var doctor = await _context.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == doctorUserId);

        if (doctor == null)
            throw new KeyNotFoundException("Médecin introuvable.");

        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == request.PatientId);

        if (patient == null)
            throw new KeyNotFoundException("Patient introuvable.");

        if (request.ValidUntil.HasValue &&
            request.ValidUntil.Value <= DateTime.UtcNow)
        {
            throw new ArgumentException(
                "La date de validité doit être dans le futur.");
        }

        if (request.Items == null || !request.Items.Any())
            throw new ArgumentException(
                "L'ordonnance doit contenir au moins un médicament.");

        var prescription = new Prescription
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow,
            ValidUntil = request.ValidUntil,
            Status = "ACTIVE"
        };

        foreach (var item in request.Items)
        {
            if (item.Quantity <= 0)
                throw new ArgumentException(
                    "La quantité doit être supérieure à zéro.");

            var medicine = await _context.Medicines
                .FirstOrDefaultAsync(m => m.Id == item.MedicineId);

            if (medicine == null)
            {
                throw new KeyNotFoundException(
                    $"Médicament introuvable : {item.MedicineId}.");
            }

            prescription.Items.Add(new PrescriptionItem
            {
                MedicineId = medicine.Id,
                MedicineName = medicine.Name,
                Dosage = item.Dosage,
                Frequency = item.Frequency,
                Duration = item.Duration,
                Quantity = item.Quantity,
                Instructions = item.Instructions
            });
        }

        _context.Prescriptions.Add(prescription);
        await _context.SaveChangesAsync();

        var created = await GetPrescriptionWithDetailsAsync(
            prescription.Id);

        return MapToResponse(created!);
    }

    // =====================================================
    // ORDONNANCES DU MEDECIN
    // =====================================================
    public async Task<List<PrescriptionResponse>> GetByDoctorAsync(
        string doctorUserId)
    {
        var prescriptions = await _context.Prescriptions
            .AsNoTracking()
            .Include(p => p.Patient)
                .ThenInclude(p => p.User)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items)
            .Where(p => p.Doctor.UserId == doctorUserId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return prescriptions.Select(MapToResponse).ToList();
    }

    // =====================================================
    // ORDONNANCES DU PATIENT
    // =====================================================
    public async Task<List<PrescriptionResponse>> GetByPatientAsync(
        string patientUserId)
    {
        var prescriptions = await _context.Prescriptions
            .AsNoTracking()
            .Include(p => p.Patient)
                .ThenInclude(p => p.User)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items)
            .Where(p => p.Patient.UserId == patientUserId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return prescriptions.Select(MapToResponse).ToList();
    }

    // =====================================================
    // ORDONNANCES POUR LE PHARMACIEN
    // =====================================================
    public async Task<List<PrescriptionResponse>> GetForPharmacistAsync()
    {
        var now = DateTime.UtcNow;

        var prescriptions = await _context.Prescriptions
            .AsNoTracking()
            .Include(p => p.Patient)
                .ThenInclude(p => p.User)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items)
            .Where(p =>
                p.Status == "ACTIVE" &&
                (p.ValidUntil == null || p.ValidUntil >= now))
            .OrderBy(p => p.CreatedAt)
            .ToListAsync();

        return prescriptions.Select(MapToResponse).ToList();
    }

    // =====================================================
    // HISTORIQUE DES DELIVRANCES
    // =====================================================
    public async Task<List<PrescriptionResponse>>
        GetDispensingHistoryAsync(string pharmacistUserId)
    {
        var pharmacist = await _context.Pharmacists
            .FirstOrDefaultAsync(p => p.UserId == pharmacistUserId);

        if (pharmacist == null)
            throw new KeyNotFoundException("Pharmacien introuvable.");

        var history = await _context.PrescriptionDispensings
            .AsNoTracking()
            .Where(d => d.PharmacistId == pharmacist.Id)
            .Include(d => d.Prescription)
                .ThenInclude(p => p.Patient)
                    .ThenInclude(p => p.User)
            .Include(d => d.Prescription)
                .ThenInclude(p => p.Doctor)
                    .ThenInclude(d => d.User)
            .Include(d => d.Prescription)
                .ThenInclude(p => p.Items)
            .OrderByDescending(d => d.DispensedAt)
            .ToListAsync();

        return history
            .Select(d => MapToResponse(d.Prescription))
            .ToList();
    }

    // =====================================================
    // DETAIL D'UNE DELIVRANCE
    // =====================================================
    public async Task<PrescriptionResponse?> GetDispensingDetailsAsync(
        int prescriptionId,
        string pharmacistUserId)
    {
        var pharmacist = await _context.Pharmacists
            .FirstOrDefaultAsync(p => p.UserId == pharmacistUserId);

        if (pharmacist == null)
            throw new KeyNotFoundException("Pharmacien introuvable.");

        var dispensing = await _context.PrescriptionDispensings
            .AsNoTracking()
            .Where(d =>
                d.PrescriptionId == prescriptionId &&
                d.PharmacistId == pharmacist.Id)
            .Include(d => d.Prescription)
                .ThenInclude(p => p.Patient)
                    .ThenInclude(p => p.User)
            .Include(d => d.Prescription)
                .ThenInclude(p => p.Doctor)
                    .ThenInclude(d => d.User)
            .Include(d => d.Prescription)
                .ThenInclude(p => p.Items)
            .FirstOrDefaultAsync();

        if (dispensing == null)
            return null;

        return MapToResponse(dispensing.Prescription);
    }

    // =====================================================
    // SIGNATURE NUMERIQUE DE L'ORDONNANCE
    // =====================================================
    public async Task<PrescriptionResponse> SignAsync(
        int prescriptionId,
        string doctorUserId)
    {
        var prescription = await _context.Prescriptions
            .Include(p => p.Patient)
                .ThenInclude(p => p.User)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId);

        if (prescription == null)
            throw new KeyNotFoundException("Ordonnance introuvable.");

        if (prescription.Doctor.UserId != doctorUserId)
            throw new UnauthorizedAccessException(
                "Vous n'êtes pas autorisé à signer cette ordonnance.");

        if (prescription.IsSigned)
            throw new InvalidOperationException(
                "Cette ordonnance est déjà signée.");

        var privateKeyPem =
            _configuration["DigitalSignature:PrivateKeyPem"];

        if (string.IsNullOrWhiteSpace(privateKeyPem))
            throw new InvalidOperationException(
                "La clé privée de signature n'est pas configurée.");

        var payload = BuildSignaturePayload(prescription);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        using var rsa = RSA.Create();
        rsa.ImportFromPem(privateKeyPem);

        var signatureBytes = rsa.SignData(
            payloadBytes,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pss);

        var hashBytes = SHA256.HashData(payloadBytes);

        prescription.SignedPayload = payload;
        prescription.SignatureValue =
            Convert.ToBase64String(signatureBytes);
        prescription.SignatureHash =
            Convert.ToHexString(hashBytes);
        prescription.SignatureAlgorithm = "RSA-PSS-SHA256";
        prescription.SignedAt = DateTime.UtcNow;
        prescription.IsSigned = true;

        await _context.SaveChangesAsync();

        return MapToResponse(prescription);
    }

    // =====================================================
    // VERIFICATION CRYPTOGRAPHIQUE DE LA SIGNATURE
    // =====================================================
    public async Task<bool> VerifySignatureAsync(int prescriptionId)
    {
        var prescription = await _context.Prescriptions
            .AsNoTracking()
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId);

        if (prescription == null)
            throw new KeyNotFoundException("Ordonnance introuvable.");

        if (!prescription.IsSigned ||
            string.IsNullOrWhiteSpace(prescription.SignedPayload) ||
            string.IsNullOrWhiteSpace(prescription.SignatureValue) ||
            string.IsNullOrWhiteSpace(prescription.SignatureHash))
        {
            return false;
        }

        var publicKeyPem =
            _configuration["DigitalSignature:PublicKeyPem"];

        if (string.IsNullOrWhiteSpace(publicKeyPem))
            throw new InvalidOperationException(
                "La clé publique de vérification n'est pas configurée.");

        var currentPayload = BuildSignaturePayload(prescription);

        if (!string.Equals(
            currentPayload,
            prescription.SignedPayload,
            StringComparison.Ordinal))
        {
            return false;
        }

        var payloadBytes = Encoding.UTF8.GetBytes(
            prescription.SignedPayload);

        byte[] signatureBytes;
        byte[] storedHash;

        try
        {
            signatureBytes = Convert.FromBase64String(
                prescription.SignatureValue);

            storedHash = Convert.FromHexString(
                prescription.SignatureHash);
        }
        catch (FormatException)
        {
            return false;
        }

        var expectedHash = SHA256.HashData(payloadBytes);

        if (!CryptographicOperations.FixedTimeEquals(
            expectedHash,
            storedHash))
        {
            return false;
        }

        using var rsa = RSA.Create();
        rsa.ImportFromPem(publicKeyPem);

        return rsa.VerifyData(
            payloadBytes,
            signatureBytes,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pss);
    }

    // =====================================================
    // GENERATION PDF DE L'ORDONNANCE AVEC QR CODE
    // =====================================================
    public async Task<byte[]?> GeneratePrescriptionPdfAsync(
        int prescriptionId,
        string patientUserId)
    {
        var prescription = await _context.Prescriptions
            .AsNoTracking()
            .Include(p => p.Patient)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p =>
                p.Id == prescriptionId &&
                p.Patient.UserId == patientUserId);

        if (prescription == null)
            return null;

        bool signatureIsValid = false;

        if (prescription.IsSigned)
        {
            signatureIsValid =
                await VerifySignatureAsync(prescription.Id);

            if (!signatureIsValid)
            {
                throw new InvalidOperationException(
                    "La signature numérique de cette ordonnance est invalide. " +
                    "Le PDF ne peut pas être généré.");
            }
        }

        QuestPDF.Settings.License = LicenseType.Community;

        var patient = prescription.Patient;
        var doctor = prescription.Doctor;

        var patientName =
            $"{patient.FirstName} {patient.LastName}";

        var doctorName = doctor.User != null
            ? $"{doctor.User.FirstName} {doctor.User.LastName}"
            : "Médecin";

        // Génération du QR Code uniquement si la signature est valide.
        byte[]? qrCodeBytes = null;
        string? verificationUrl = null;

        if (prescription.IsSigned && signatureIsValid)
        {
            var frontendBaseUrl =
                _configuration["Frontend:BaseUrl"]
                ?? "http://localhost:4200";

            frontendBaseUrl = frontendBaseUrl.TrimEnd('/');

            verificationUrl =
                $"{frontendBaseUrl}/verify-prescription/{prescription.Id}";

            using var qrGenerator = new QRCodeGenerator();

            using var qrData = qrGenerator.CreateQrCode(
                verificationUrl,
                QRCodeGenerator.ECCLevel.Q);

            var qrCode = new PngByteQRCode(qrData);

            qrCodeBytes = qrCode.GetGraphic(10);
        }

        var pdf = Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(style => style.FontSize(10));

                page.Header().Column(column =>
                {
                    column.Item().AlignCenter()
                        .Text("ORDONNANCE MÉDICALE")
                        .FontSize(22)
                        .Bold()
                        .FontColor(Colors.Blue.Darken2);

                    column.Item().PaddingTop(5).AlignCenter()
                        .Text($"N° {prescription.Id}")
                        .FontSize(11);

                    column.Item().PaddingVertical(12)
                        .LineHorizontal(1)
                        .LineColor(Colors.Grey.Lighten1);
                });

                page.Content().Column(column =>
                {
                    column.Spacing(12);

                    column.Item().Text("INFORMATIONS DU MÉDECIN")
                        .Bold()
                        .FontSize(12)
                        .FontColor(Colors.Blue.Darken2);

                    column.Item().Text($"Nom : Dr {doctorName}");
                    column.Item().Text(
                        $"N° de licence : {doctor.LicenseNumber}");

                    column.Item().Text(
                        $"Adresse du cabinet : " +
                        $"{doctor.ClinicAddress ?? "Non renseignée"}");

                    column.Item().PaddingVertical(5)
                        .LineHorizontal(1)
                        .LineColor(Colors.Grey.Lighten2);

                    column.Item().Text("INFORMATIONS DU PATIENT")
                        .Bold()
                        .FontSize(12)
                        .FontColor(Colors.Blue.Darken2);

                    column.Item().Text($"Nom : {patientName}");
                    column.Item().Text($"Email : {patient.Email}");

                    column.Item().Text(
                        $"Téléphone : " +
                        $"{patient.PhoneNumber ?? "Non renseigné"}");

                    if (patient.DateOfBirth.HasValue)
                    {
                        column.Item().Text(
                            $"Date de naissance : " +
                            $"{patient.DateOfBirth.Value:dd/MM/yyyy}");
                    }

                    column.Item().PaddingVertical(5)
                        .LineHorizontal(1)
                        .LineColor(Colors.Grey.Lighten2);

                    column.Item().Text("PRESCRIPTION")
                        .Bold()
                        .FontSize(14)
                        .FontColor(Colors.Blue.Darken2);

                    foreach (var item in prescription.Items)
                    {
                        column.Item().Padding(10)
                            .Border(1)
                            .BorderColor(Colors.Grey.Lighten2)
                            .Column(medicine =>
                            {
                                medicine.Spacing(4);

                                medicine.Item().Text(item.MedicineName)
                                    .Bold()
                                    .FontSize(12);

                                medicine.Item().Text(
                                    $"Dosage : {item.Dosage}");

                                medicine.Item().Text(
                                    $"Fréquence : {item.Frequency}");

                                medicine.Item().Text(
                                    $"Durée : {item.Duration}");

                                medicine.Item().Text(
                                    $"Quantité : {item.Quantity}");

                                if (!string.IsNullOrWhiteSpace(
                                    item.Instructions))
                                {
                                    medicine.Item().Text(
                                        $"Instructions : {item.Instructions}");
                                }
                            });
                    }

                    if (!string.IsNullOrWhiteSpace(prescription.Notes))
                    {
                        column.Item().PaddingTop(5)
                            .Text("NOTES")
                            .Bold()
                            .FontSize(12);

                        column.Item().Text(prescription.Notes);
                    }

                    column.Item().PaddingVertical(5)
                        .LineHorizontal(1)
                        .LineColor(Colors.Grey.Lighten2);

                    column.Item().Text(
                        $"Date de création : " +
                        $"{prescription.CreatedAt:dd/MM/yyyy HH:mm} UTC");

                    column.Item().Text(
                        $"Valable jusqu'au : " +
                        $"{(prescription.ValidUntil.HasValue
                            ? prescription.ValidUntil.Value.ToString("dd/MM/yyyy")
                            : "Non précisée")}");

                    column.Item().Text(
                        $"Statut : {prescription.Status}");

                    // Signature numérique sur la première page.
                    column.Item().PaddingTop(10)
                        .Border(1)
                        .BorderColor(Colors.Grey.Lighten1)
                        .Padding(10)
                        .Column(signature =>
                        {
                            signature.Spacing(5);

                            signature.Item().Text("SIGNATURE NUMÉRIQUE")
                                .Bold()
                                .FontSize(12);

                            if (prescription.IsSigned && signatureIsValid)
                            {
                                signature.Item()
                                    .Text("Signature vérifiée : VALIDE")
                                    .Bold()
                                    .FontColor(Colors.Green.Darken2);

                                signature.Item().Text(
                                    $"Date de signature : " +
                                    $"{prescription.SignedAt:dd/MM/yyyy HH:mm} UTC");

                                signature.Item().Text(
                                    $"Algorithme : " +
                                    $"{prescription.SignatureAlgorithm}");
                            }
                            else
                            {
                                signature.Item()
                                    .Text("ORDONNANCE NON SIGNÉE")
                                    .Bold()
                                    .FontColor(Colors.Red.Darken2);
                            }
                        });

                    // Deuxième page : QR Code et empreinte SHA-256.
                    if (qrCodeBytes != null &&
                        !string.IsNullOrWhiteSpace(verificationUrl))
                    {
                        column.Item().PageBreak();

                        column.Item().PaddingTop(15)
                            .Text("VÉRIFICATION DE L'ORDONNANCE")
                            .Bold()
                            .FontSize(16)
                            .FontColor(Colors.Blue.Darken2);

                        column.Item().Text(
                            "Cette page permet de vérifier l'authenticité " +
                            "et l'intégrité de votre ordonnance.")
                            .FontSize(10);

                        column.Item().PaddingTop(20)
                            .Border(1)
                            .BorderColor(Colors.Grey.Lighten1)
                            .Padding(15)
                            .Row(row =>
                            {
                                row.ConstantItem(150)
                                    .Height(150)
                                    .Image(qrCodeBytes)
                                    .FitArea();

                                row.RelativeItem()
                                    .PaddingLeft(15)
                                    .Column(verification =>
                                    {
                                        verification.Spacing(8);

                                        verification.Item()
                                            .Text("SCANNER LE QR CODE")
                                            .Bold()
                                            .FontSize(12)
                                            .FontColor(Colors.Blue.Darken2);

                                        verification.Item()
                                            .Text(
                                                "Scannez ce QR Code avec votre " +
                                                "téléphone pour ouvrir la page " +
                                                "de vérification de l'ordonnance.")
                                            .FontSize(9);

                                        verification.Item()
                                            .PaddingTop(5)
                                            .Text("Résultat de vérification : VALIDE")
                                            .Bold()
                                            .FontColor(Colors.Green.Darken2);
                                    });
                            });

                        column.Item().PaddingTop(20)
                            .Text("EMPREINTE NUMÉRIQUE SHA-256")
                            .Bold()
                            .FontSize(12)
                            .FontColor(Colors.Blue.Darken2);

                        column.Item()
                            .Border(1)
                            .BorderColor(Colors.Grey.Lighten2)
                            .Padding(10)
                            .Text(prescription.SignatureHash ?? "")
                            .FontSize(9);

                        column.Item().PaddingTop(15)
                            .Text("Lien de vérification :")
                            .Bold()
                            .FontSize(10);

                        column.Item()
                            .Text(verificationUrl)
                            .FontSize(9)
                            .FontColor(Colors.Blue.Darken2);

                        column.Item().PaddingTop(15)
                            .Text(
                                "Important : le QR Code contient uniquement " +
                                "le lien vers la page de vérification. " +
                                "L'authenticité de l'ordonnance est contrôlée " +
                                "par le serveur à l'aide de la signature numérique.")
                            .FontSize(9);
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span(
                        "Document généré électroniquement - Page ");

                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        return pdf.GeneratePdf();
    }

    // =====================================================
    // CONSTRUIRE LE CONTENU IMMUTABLE A SIGNER
    // =====================================================
    private static string BuildSignaturePayload(
        Prescription prescription)
    {
        var payload = new
        {
            PrescriptionId = prescription.Id,
            PatientId = prescription.PatientId,
            DoctorId = prescription.DoctorId,
            Notes = prescription.Notes,
            CreatedAt = prescription.CreatedAt,
            ValidUntil = prescription.ValidUntil,

            Items = prescription.Items
                .OrderBy(i => i.Id)
                .Select(i => new
                {
                    ItemId = i.Id,
                    i.MedicineId,
                    i.MedicineName,
                    i.Dosage,
                    i.Frequency,
                    i.Duration,
                    i.Quantity,
                    i.Instructions
                })
                .ToList()
        };

        return JsonSerializer.Serialize(payload);
    }

    // =====================================================
    // DELIVRANCE D'UNE ORDONNANCE
    // =====================================================
    public async Task<PrescriptionResponse> DispenseAsync(
        int prescriptionId,
        string pharmacistUserId)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted);

        var pharmacist = await _context.Pharmacists
            .FirstOrDefaultAsync(p => p.UserId == pharmacistUserId);

        if (pharmacist == null)
            throw new KeyNotFoundException("Pharmacien introuvable.");

        var lockedPrescriptions = await _context.Prescriptions
            .FromSqlInterpolated($@"
                SELECT *
                FROM ""Prescriptions""
                WHERE ""Id"" = {prescriptionId}
                FOR UPDATE")
            .AsTracking()
            .ToListAsync();

        var prescription = lockedPrescriptions.SingleOrDefault();

        if (prescription == null)
            throw new KeyNotFoundException("Ordonnance introuvable.");

        if (prescription.Status != "ACTIVE")
        {
            throw new InvalidOperationException(
                "Cette ordonnance n'est plus active ou a déjà été délivrée.");
        }

        var now = DateTime.UtcNow;

        if (prescription.ValidUntil.HasValue &&
            prescription.ValidUntil.Value < now)
        {
            throw new InvalidOperationException(
                "Cette ordonnance est expirée.");
        }

        await _context.Entry(prescription)
            .Collection(p => p.Items)
            .LoadAsync();

        if (prescription.Items == null ||
            !prescription.Items.Any())
        {
            throw new InvalidOperationException(
                "Cette ordonnance ne contient aucun médicament.");
        }

        var requiredMedicines = prescription.Items
            .GroupBy(i => i.MedicineId)
            .Select(g => new
            {
                MedicineId = g.Key,
                Quantity = g.Sum(i => i.Quantity)
            })
            .OrderBy(x => x.MedicineId)
            .ToList();

        var stocksToUpdate =
            new List<(PharmacyStock Stock, int Quantity)>();

        foreach (var required in requiredMedicines)
        {
            var lockedStocks = await _context.PharmacyStocks
                .FromSqlInterpolated($@"
                    SELECT *
                    FROM ""PharmacyStocks""
                    WHERE ""PharmacistId"" = {pharmacist.Id}
                    AND ""MedicineId"" = {required.MedicineId}
                    FOR UPDATE")
                .AsTracking()
                .ToListAsync();

            var stock = lockedStocks.SingleOrDefault();

            if (stock == null)
            {
                throw new InvalidOperationException(
                    $"Le médicament {required.MedicineId} " +
                    "n'est pas disponible dans votre stock.");
            }

            if (stock.Quantity < required.Quantity)
            {
                throw new InvalidOperationException(
                    $"Stock insuffisant pour le médicament " +
                    $"{required.MedicineId}. Disponible : " +
                    $"{stock.Quantity}, nécessaire : {required.Quantity}.");
            }

            stocksToUpdate.Add((stock, required.Quantity));
        }

        foreach (var item in stocksToUpdate)
        {
            item.Stock.Quantity -= item.Quantity;
            item.Stock.UpdatedAt = now;
        }

        prescription.Status = "DISPENSED";
        prescription.DispensedAt = now;
        prescription.DispensedByPharmacistId = pharmacist.Id;

        var dispensing = new PrescriptionDispensing
        {
            PrescriptionId = prescription.Id,
            PharmacistId = pharmacist.Id,
            DispensedAt = now
        };

        _context.PrescriptionDispensings.Add(dispensing);

        var patient = await _context.Patients
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.Id == prescription.PatientId);

        if (patient == null || patient.User == null)
        {
            throw new KeyNotFoundException(
                "Le compte du patient est introuvable.");
        }

        await _notificationService.CreateAsync(
            patient.UserId,
            "Médicaments dispensés",
            $"Votre ordonnance numéro {prescription.Id} a été dispensée avec succès. Vous pouvez récupérer vos médicaments à la pharmacie.",
            "PRESCRIPTION_DISPENSED",
            prescription.Id);

        await transaction.CommitAsync();

        var updatedPrescription =
            await GetPrescriptionWithDetailsAsync(prescriptionId);

        return MapToResponse(updatedPrescription!);
    }

    // =====================================================
    // RECUPERER UNE ORDONNANCE AVEC SES DETAILS
    // =====================================================
    private async Task<Prescription?> GetPrescriptionWithDetailsAsync(
        int prescriptionId)
    {
        return await _context.Prescriptions
            .AsNoTracking()
            .Include(p => p.Patient)
                .ThenInclude(p => p.User)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items)
            .FirstOrDefaultAsync(p => p.Id == prescriptionId);
    }

    // =====================================================
    // CONVERSION ENTITY VERS DTO
    // =====================================================
    private static PrescriptionResponse MapToResponse(
        Prescription prescription)
    {
        return new PrescriptionResponse
        {
            Id = prescription.Id,

            PatientId = prescription.PatientId,
            PatientName = prescription.Patient?.User != null
                ? $"{prescription.Patient.User.FirstName} {prescription.Patient.User.LastName}"
                : string.Empty,

            DoctorId = prescription.DoctorId,
            DoctorName = prescription.Doctor?.User != null
                ? $"{prescription.Doctor.User.FirstName} {prescription.Doctor.User.LastName}"
                : string.Empty,

            Notes = prescription.Notes,
            CreatedAt = prescription.CreatedAt,
            ValidUntil = prescription.ValidUntil,
            Status = prescription.Status,

            DispensedAt = prescription.DispensedAt,
            DispensedByPharmacistId =
                prescription.DispensedByPharmacistId,

            IsSigned = prescription.IsSigned,
            SignedAt = prescription.SignedAt,
            SignatureHash = prescription.SignatureHash,
            SignatureAlgorithm = prescription.SignatureAlgorithm,

            Items = prescription.Items.Select(item =>
                new PrescriptionItemResponse
                {
                    Id = item.Id,
                    MedicineId = item.MedicineId,
                    MedicineName = item.MedicineName,
                    Dosage = item.Dosage,
                    Frequency = item.Frequency,
                    Duration = item.Duration,
                    Quantity = item.Quantity,
                    Instructions = item.Instructions
                }).ToList()
        };
    }
}
