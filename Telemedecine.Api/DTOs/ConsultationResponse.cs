namespace Telemedecine.Api.DTOs.Consultations;

public class ConsultationResponse
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public string MeetingUrl { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime? StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }
}