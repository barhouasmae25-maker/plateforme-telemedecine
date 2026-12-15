
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;
using Telemedecine.Api.Models;

namespace Telemedecine.Api.Services;

public class DoctorService : IDoctorService
{
    private readonly AppDbContext _db;

    public DoctorService(AppDbContext db)
    {
        _db = db;
    }

    // =========================================
    // GET DOCTOR PROFILE
    // =========================================
    public async Task<DoctorProfileResponse?> GetProfileAsync(
        string userId)
    {
        var doctor = await _db.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (doctor is null)
            return null;

        return MapToResponse(doctor);
    }

    // =========================================
    // UPDATE DOCTOR PROFILE
    // =========================================
    public async Task<DoctorProfileResponse?> UpdateProfileAsync(
        string userId,
        UpdateDoctorProfileRequest request)
    {
        var doctor = await _db.Doctors
            .Include(d => d.User)
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (doctor is null)
            return null;

        doctor.Specialty = request.Specialty.Trim();
        doctor.ClinicAddress = request.ClinicAddress?.Trim();
        doctor.Description = request.Description?.Trim();
        doctor.ConsultationFee = request.ConsultationFee;

        await _db.SaveChangesAsync();

        return MapToResponse(doctor);
    }

    // =========================================
    // MAP DOCTOR PROFILE
    // =========================================
    private static DoctorProfileResponse MapToResponse(
        Doctor doctor)
    {
        return new DoctorProfileResponse(
            doctor.Id,
            doctor.UserId,
            doctor.User.FirstName,
            doctor.User.LastName,
            doctor.User.Email ?? string.Empty,
            doctor.User.PhoneNumber,
            doctor.Specialty,
            doctor.LicenseNumber,
            doctor.ClinicAddress,
            doctor.Description,
            doctor.ConsultationFee,
            doctor.CreatedAt
        );
    }

    // =========================================
    // GET AVAILABLE DOCTORS
    // =========================================
    public async Task<List<AvailableDoctorResponse>>
        GetAvailableDoctorsAsync()
    {
        return await _db.Doctors
            .AsNoTracking()
            .Include(d => d.User)
            .Where(d =>
                d.User.IsActive &&
                d.User.IsProfessionalApproved)
            .OrderBy(d => d.User.FirstName)
            .Select(d => new AvailableDoctorResponse(
                d.Id,
                d.User.FirstName,
                d.User.LastName,
                d.Specialty,
                d.ClinicAddress,
                d.Description,
                d.ConsultationFee
            ))
            .ToListAsync();
    }

    // =========================================
    // GET DOCTOR APPOINTMENTS WITH PAYMENT INFO
    // INCLUDING CANCELLED APPOINTMENTS
    // =========================================
    public async Task<List<DoctorAppointmentResponse>>
        GetAppointmentsAsync(string userId)
    {
        var doctor = await _db.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (doctor is null)
            return new List<DoctorAppointmentResponse>();

        // No status filter: all appointments are returned,
        // including Pending, Confirmed, Rejected and Cancelled.
        var appointments = await _db.Appointments
            .AsNoTracking()
            .Include(a => a.Patient)
            .ThenInclude(p => p.User)
            .Where(a => a.DoctorId == doctor.Id)
            .OrderByDescending(a => a.StartAt)
            .ToListAsync();

        var appointmentIds = appointments
            .Select(a => a.Id)
            .ToList();

        var payments = await _db.Payments
            .AsNoTracking()
            .Where(p => appointmentIds.Contains(p.AppointmentId))
            .ToListAsync();

        var paymentByAppointment = payments
            .GroupBy(p => p.AppointmentId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(p => p.CreatedAt)
                    .ThenByDescending(p => p.Id)
                    .First()
            );

        var result = appointments.Select(a =>
        {
            paymentByAppointment.TryGetValue(
                a.Id,
                out var payment
            );

            return new DoctorAppointmentResponse(
                a.Id,
                a.PatientId,
                a.Patient.FirstName,
                a.Patient.LastName,
                a.Patient.Email,
                a.Patient.PhoneNumber,
                a.StartAt,
                a.EndAt,
                a.Reason,
                a.Status.ToString(),
                a.CancellationReason,
                a.CreatedAt,
                payment?.Status.ToString(),
                payment?.Amount,
                payment?.Currency,
                payment?.PaidAt
            );
        }).ToList();

        return result;
    }

    // =========================================
    // UPDATE APPOINTMENT STATUS
    // =========================================
    public async Task<(
        bool Succeeded,
        int StatusCode,
        string Message
    )> UpdateAppointmentStatusAsync(
        string userId,
        int appointmentId,
        AppointmentStatus status)
    {
        var doctor = await _db.Doctors
            .FirstOrDefaultAsync(d => d.UserId == userId);

        if (doctor is null)
        {
            return (
                false,
                404,
                "Profil médecin introuvable."
            );
        }

        var appointment = await _db.Appointments
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.DoctorId == doctor.Id
            );

        if (appointment is null)
        {
            return (
                false,
                404,
                "Rendez-vous introuvable."
            );
        }

        if (appointment.Status != AppointmentStatus.Pending)
        {
            return (
                false,
                409,
                "Ce rendez-vous a déjà été traité."
            );
        }

        if (status != AppointmentStatus.Confirmed &&
            status != AppointmentStatus.Rejected)
        {
            return (
                false,
                400,
                "Statut non autorisé."
            );
        }

        appointment.Status = status;

        await _db.SaveChangesAsync();

        return (
            true,
            200,
            "Statut du rendez-vous modifié avec succès."
        );
    }
}
