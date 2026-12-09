
using System.ComponentModel.DataAnnotations;

namespace Telemedecine.Api.DTOs;

public class UpdatePharmacistProfileRequest
{
    [Required]
    [MaxLength(150)]
    public string PharmacyName { get; set; } = string.Empty;

    [Required]
    [MaxLength(250)]
    public string PharmacyAddress { get; set; } = string.Empty;

    [MaxLength(100)]
    public string City { get; set; } = string.Empty;
}
