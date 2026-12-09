
using Telemedecine.Api.Models;

namespace Telemedecine.Api.DTOs;

public record PaymentResponse(
    int Id,
    int AppointmentId,
    decimal Amount,
    string Currency,
    PaymentStatus Status,
    string PaymentMethod,
    DateTime CreatedAt,
    DateTime? PaidAt
);
