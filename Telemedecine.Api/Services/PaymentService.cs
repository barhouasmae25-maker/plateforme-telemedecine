
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Data;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Services;

public class PaymentService : IPaymentService
{
    private readonly AppDbContext _context;

    public PaymentService(AppDbContext context)
    {
        _context = context;
    }

    // ==========================================
    // 1. INITIATE PAYMENT
    // ==========================================

    public async Task<PaymentResponse> InitiateAsync(
        int appointmentId,
        string userId)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient == null)
            throw new KeyNotFoundException("Patient not found.");

        var appointment = await _context.Appointments
            .Include(a => a.Doctor)
            .FirstOrDefaultAsync(a =>
                a.Id == appointmentId &&
                a.PatientId == patient.Id);

        if (appointment == null)
            throw new KeyNotFoundException("Appointment not found.");

        if (appointment.Status == AppointmentStatus.Cancelled ||
            appointment.Status == AppointmentStatus.Rejected ||
            appointment.Status == AppointmentStatus.Completed)
        {
            throw new InvalidOperationException(
                "Payment is not allowed for this appointment.");
        }

        if (appointment.Doctor.ConsultationFee <= 0)
        {
            throw new InvalidOperationException(
                "Invalid consultation fee.");
        }

        var payment = await _context.Payments
            .FirstOrDefaultAsync(p =>
                p.AppointmentId == appointmentId);

        if (payment != null)
        {
            if (payment.Status == PaymentStatus.Paid)
            {
                throw new InvalidOperationException(
                    "This appointment is already paid.");
            }

            if (payment.Status == PaymentStatus.Pending)
                return ToResponse(payment);

            // Retry after failed payment
            payment.Status = PaymentStatus.Pending;
            payment.PaidAt = null;
            payment.CreatedAt = DateTime.UtcNow;
        }
        else
        {
            payment = new Payment
            {
                AppointmentId = appointment.Id,
                Amount = appointment.Doctor.ConsultationFee,
                Currency = "MAD",
                Status = PaymentStatus.Pending,
                PaymentMethod = "SIMULATION",
                CreatedAt = DateTime.UtcNow
            };

            _context.Payments.Add(payment);
        }

        await _context.SaveChangesAsync();

        return ToResponse(payment);
    }

    // ==========================================
    // 2. SIMULATE PAYMENT
    // ==========================================

    public async Task<PaymentResponse> SimulateAsync(
        int paymentId,
        string userId,
        bool success)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient == null)
            throw new KeyNotFoundException("Patient not found.");

        var payment = await _context.Payments
            .Include(p => p.Appointment)
            .FirstOrDefaultAsync(p =>
                p.Id == paymentId &&
                p.Appointment.PatientId == patient.Id);

        if (payment == null)
            throw new KeyNotFoundException("Payment not found.");

        if (payment.Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException(
                "Only pending payments can be simulated.");
        }

        if (success)
        {
            payment.Status = PaymentStatus.Paid;
            payment.PaidAt = DateTime.UtcNow;
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.PaidAt = null;
        }

        await _context.SaveChangesAsync();

        return ToResponse(payment);
    }

    // ==========================================
    // 3. GET PAYMENT BY APPOINTMENT
    // ==========================================

    public async Task<PaymentResponse?> GetByAppointmentAsync(
        int appointmentId,
        string userId)
    {
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.UserId == userId);

        if (patient == null)
            throw new KeyNotFoundException("Patient not found.");

        var payment = await _context.Payments
            .Include(p => p.Appointment)
            .FirstOrDefaultAsync(p =>
                p.AppointmentId == appointmentId &&
                p.Appointment.PatientId == patient.Id);

        if (payment == null)
            return null;

        return ToResponse(payment);
    }

    // ==========================================
    // 4. MAP PAYMENT RESPONSE
    // ==========================================

    private static PaymentResponse ToResponse(Payment payment)
    {
        return new PaymentResponse(
            payment.Id,
            payment.AppointmentId,
            payment.Amount,
            payment.Currency,
            payment.Status,
            payment.PaymentMethod,
            payment.CreatedAt,
            payment.PaidAt
        );
    }
}
