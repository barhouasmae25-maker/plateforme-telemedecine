
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Telemedecine.Api.Models;

public class Consultation
{
    public int Id { get; set; }

    [Required]
    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    [Required]
    [MaxLength(150)]
    public string MeetingRoom { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? MeetingUrl { get; set; }

    public ConsultationStatus Status { get; set; }
        = ConsultationStatus.Scheduled;

    public DateTime? StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public DateTime CreatedAt { get; set; }
        = DateTime.UtcNow;
}
