
using Telemedecine.Api.DTOs.Consultations;

namespace Telemedecine.Api.Services.Interfaces;

public interface IConsultationService
{
    Task<ConsultationResponse?> GetForPatientAsync(
        string userId,
        int appointmentId);

    Task<ConsultationResponse?> GetForDoctorAsync(
        string userId,
        int appointmentId);

    Task<ConsultationResponse?> StartConsultationAsync(
        string userId,
        int appointmentId);

    Task<ConsultationResponse?> EndConsultationAsync(
        string userId,
        int appointmentId);
}
