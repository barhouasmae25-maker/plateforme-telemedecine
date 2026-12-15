
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs.Consultations;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class ConsultationService : IConsultationService
{
    private readonly AppDbContext _context;

    public ConsultationService(AppDbContext context)
    {
        _context = context;
    }

    // Patient : consulter sa propre consultation
    public async Task<ConsultationResponse?> GetForPatientAsync(
        string userId,
        int appointmentId)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Consultation)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Patient.UserId == userId);

        if (appointment?.Consultation == null)
            return null;

        return MapToResponse(appointment.Consultation);
    }

    // Médecin : consulter sa propre consultation
    public async Task<ConsultationResponse?> GetForDoctorAsync(
        string userId,
        int appointmentId)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Doctor)
            .Include(a => a.Consultation)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Doctor.UserId == userId);

        if (appointment?.Consultation == null)
            return null;

        return MapToResponse(appointment.Consultation);
    }

    // Médecin : démarrer la consultation après paiement
    public async Task<ConsultationResponse?> StartConsultationAsync(
        string userId,
        int appointmentId)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Doctor)
            .Include(a => a.Consultation)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.Doctor.UserId == userId);

        if (appointment == null)
            return null;

        // Vérifier que le rendez-vous est confirmé
        if (appointment.Status != AppointmentStatus.Confirmed)
        {
            throw new InvalidOperationException(
                "Le rendez-vous doit être confirmé.");
        }

        // Vérifier que le paiement est effectué
        var isPaid = await _context.Payments.AnyAsync(p =>
            p.AppointmentId == appointmentId &&
            p.Status == PaymentStatus.Paid);

        if (!isPaid)
        {
            throw new InvalidOperationException(
                "Le patient doit effectuer le paiement avant de démarrer la consultation.");
        }

        var consultation = appointment.Consultation;

        // Créer la consultation si elle n'existe pas
        if (consultation == null)
        {
            var room = $"telemedecine-{Guid.NewGuid():N}";

            consultation = new Consultation
            {
                AppointmentId = appointmentId,
                MeetingRoom = room,
                MeetingUrl = $"https://meet.jit.si/{room}",
                Status = ConsultationStatus.Scheduled
            };

            _context.Consultations.Add(consultation);
        }

        if (consultation.Status == ConsultationStatus.Cancelled)
        {
            throw new InvalidOperationException(
                "Cette consultation est annulée.");
        }

        if (consultation.Status == ConsultationStatus.Completed)
        {
            throw new InvalidOperationException(
                "Cette consultation est déjà terminée.");
        }

        // Démarrer la consultation
        if (consultation.Status == ConsultationStatus.Scheduled)
        {
            consultation.Status = ConsultationStatus.InProgress;
            consultation.StartedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return MapToResponse(consultation);
    }

    // Médecin : terminer la consultation
    public async Task<ConsultationResponse?> EndConsultationAsync(
        string userId,
        int appointmentId)
    {
        var consultation = await _context.Consultations
            .Include(c => c.Appointment)
                .ThenInclude(a => a.Doctor)
            .FirstOrDefaultAsync(c =>
                c.AppointmentId == appointmentId &&
                c.Appointment.Doctor.UserId == userId);

        if (consultation == null)
            return null;

        if (consultation.Status != ConsultationStatus.InProgress)
        {
            throw new InvalidOperationException(
                "La consultation n'est pas en cours.");
        }

        consultation.Status = ConsultationStatus.Completed;
        consultation.EndedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToResponse(consultation);
    }

    // Mapper la consultation vers DTO
    private static ConsultationResponse MapToResponse(
        Consultation consultation)
    {
        return new ConsultationResponse
        {
            Id = consultation.Id,
            AppointmentId = consultation.AppointmentId,
            MeetingUrl = consultation.MeetingUrl ?? string.Empty,
            Status = consultation.Status.ToString(),
            StartedAt = consultation.StartedAt,
            EndedAt = consultation.EndedAt
        };
    }
}
