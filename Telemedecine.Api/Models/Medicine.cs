
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.Models;

public class Medicine
{
    public int Id { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string ActiveIngredient { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Dosage { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Form { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool RequiresPrescription { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
