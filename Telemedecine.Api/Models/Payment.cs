using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Telemedecine.Api.Models;

public class Payment
{
    public int Id { get; set; }

    [Required]
    public int AppointmentId { get; set; }

    public Appointment Appointment { get; set; } = null!;

    [Required]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(3)]
    public string Currency { get; set; } = "MAD";

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [MaxLength(50)]
    public string PaymentMethod { get; set; } = "SIMULATION";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? PaidAt { get; set; }
}