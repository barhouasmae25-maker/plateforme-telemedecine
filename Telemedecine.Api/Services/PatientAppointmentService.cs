
using System.Data;
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class PatientAppointmentService : IPatientAppointmentService
{
    private readonly AppDbContext _db;

    // Espaces de verrous différents pour médecins et patients.
    private const int DoctorLockNamespace = 74101;
    private const int PatientLockNamespace = 74102;

    public PatientAppointmentService(AppDbContext db)
    {
        _db = db;
    }

    // =========================================
    // CREATE APPOINTMENT
    // =========================================

    public async Task<(bool Succeeded, int StatusCode, string Message,
        PatientAppointmentResponse? Data)> CreateAsync(
        string userId,
        CreateAppointmentRequest request)
    {
        // 1. Vérifier le patient
        var patient = await _db.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient is null)
        {
            return (false, 404,
                "Profil patient introuvable.", null);
        }

        // 2. Vérifier les dates
        var startAt = request.StartAt;
        var endAt = request.EndAt;

        if (startAt.Kind != DateTimeKind.Utc ||
            endAt.Kind != DateTimeKind.Utc)
        {
            return (false, 400,
                "Les dates doivent être envoyées en UTC.", null);
        }

        if (startAt <= DateTime.UtcNow)
        {
            return (false, 400,
                "La date du rendez-vous doit être dans le futur.", null);
        }

        if (endAt <= startAt)
        {
            return (false, 400,
                "L'heure de fin doit être après l'heure de début.", null);
        }

        // 3. Vérifier le médecin
        var doctor = await _db.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.Id == request.DoctorId);

        if (doctor is null ||
            !doctor.User.IsProfessionalApproved ||
            !doctor.User.IsActive)
        {
            return (false, 404,
                "Médecin introuvable ou non approuvé.", null);
        }

        // 4. Démarrer une transaction
        await using var transaction =
            await _db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted);

        // 5. Verrouiller le médecin
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({DoctorLockNamespace}, {doctor.Id})");

        // 6. Verrouiller le patient
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock({PatientLockNamespace}, {patient.Id})");

        // 7. Vérifier les conflits du médecin
        var doctorConflict = await _db.Appointments.AnyAsync(a =>
            a.DoctorId == doctor.Id &&
            (a.Status == AppointmentStatus.Pending ||
             a.Status == AppointmentStatus.Confirmed) &&
            startAt < a.EndAt &&
            endAt > a.StartAt);

        if (doctorConflict)
        {
            return (false, 409,
                "Le médecin a déjà un rendez-vous pendant cette période.",
                null);
        }

        // 8. Vérifier les conflits du patient
        var patientConflict = await _db.Appointments.AnyAsync(a =>
            a.PatientId == patient.Id &&
            (a.Status == AppointmentStatus.Pending ||
             a.Status == AppointmentStatus.Confirmed) &&
            startAt < a.EndAt &&
            endAt > a.StartAt);

        if (patientConflict)
        {
            return (false, 409,
                "Vous avez déjà un rendez-vous pendant cette période.",
                null);
        }

        // 9. Créer le rendez-vous
        var appointment = new Appointment
        {
            PatientId = patient.Id,
            DoctorId = doctor.Id,
            StartAt = startAt,
            EndAt = endAt,
            Reason = request.Reason?.Trim(),
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.Appointments.Add(appointment);

        await _db.SaveChangesAsync();

        // 10. Valider la transaction
        await transaction.CommitAsync();

        // 11. Retourner la réponse
        var response = new PatientAppointmentResponse(
            appointment.Id,
            doctor.Id,
            doctor.User.FirstName,
            doctor.User.LastName,
            doctor.Specialty,
            appointment.StartAt,
            appointment.EndAt,
            appointment.Reason,
            appointment.Status.ToString(),
            appointment.CreatedAt,
            appointment.CancellationReason
        );

        return (true, 201,
            "Votre demande de rendez-vous a été envoyée.",
            response);
    }

    // =========================================
    // GET MY APPOINTMENTS
    // =========================================

    public async Task<List<PatientAppointmentResponse>>
        GetMyAppointmentsAsync(string userId)
    {
        var patient = await _db.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient is null)
            return new List<PatientAppointmentResponse>();

        var appointments = await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Doctor)
            .ThenInclude(d => d.User)
            .Where(a => a.PatientId == patient.Id)
            .OrderByDescending(a => a.StartAt)
            .ToListAsync();

        return appointments.Select(a =>
            new PatientAppointmentResponse(
                a.Id,
                a.DoctorId,
                a.Doctor.User.FirstName,
                a.Doctor.User.LastName,
                a.Doctor.Specialty,
                a.StartAt,
                a.EndAt,
                a.Reason,
                a.Status.ToString(),
                a.CreatedAt,
                a.CancellationReason
            )
        ).ToList();
    }

    // =========================================
    // CANCEL APPOINTMENT
    // =========================================

    public async Task<(bool Succeeded, int StatusCode, string Message)>
        CancelAsync(
            string userId,
            int appointmentId,
            string? reason)
    {
        // 1. Vérifier le patient
        var patient = await _db.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient is null)
            return (false, 404, "Profil patient introuvable.");

        // 2. Vérifier que le rendez-vous appartient au patient
        var appointment = await _db.Appointments
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.PatientId == patient.Id);

        if (appointment is null)
            return (false, 404, "Rendez-vous introuvable.");

        // 3. Vérifier le statut
        if (appointment.Status != AppointmentStatus.Pending &&
            appointment.Status != AppointmentStatus.Confirmed)
        {
            return (false, 400,
                "Ce rendez-vous ne peut plus être annulé.");
        }

        // 4. Vérifier la longueur du motif
        var cancellationReason = reason?.Trim();

        if (cancellationReason?.Length > 1000)
        {
            return (false, 400,
                "Le motif d'annulation ne doit pas dépasser 1000 caractères.");
        }

        // 5. Enregistrer l'annulation et son motif
        appointment.Status = AppointmentStatus.Cancelled;

        appointment.CancellationReason =
            string.IsNullOrWhiteSpace(cancellationReason)
                ? null
                : cancellationReason;

        await _db.SaveChangesAsync();

        return (true, 200,
            "Rendez-vous annulé avec succès.");
    }
}
