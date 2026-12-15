
using Telemedecine.Api.DTOs;

namespace Telemedecine.Api.Services.Interfaces;

public interface IPaymentService
{
    Task<PaymentResponse> InitiateAsync(
        int appointmentId,
        string userId);

    Task<PaymentResponse> SimulateAsync(
        int paymentId,
        string userId,
        bool success);

    Task<PaymentResponse?> GetByAppointmentAsync(
        int appointmentId,
        string userId);
}

