
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/pharmacist")]
[Authorize(Roles = "PHARMACIEN")]
public class PharmacistController : ControllerBase
{
    private readonly IPharmacistService _pharmacistService;
    private readonly IPharmacistRegistrationService _registrationService;

    public PharmacistController(
        IPharmacistService pharmacistService,
        IPharmacistRegistrationService registrationService)
    {
        _pharmacistService = pharmacistService;
        _registrationService = registrationService;
    }

    // Inscription publique du pharmacien
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] PharmacistRegisterRequest request)
    {
        var result = await _registrationService.RegisterAsync(request);

        if (!result.Succeeded)
        {
            return StatusCode(result.StatusCode, new
            {
                message = result.Message,
                errors = result.Data
            });
        }

        return StatusCode(result.StatusCode, new
        {
            message = result.Message,
            pharmacist = result.Data
        });
    }

    // Consulter le profil du pharmacien connecté
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var profile = await _pharmacistService.GetProfileAsync(userId);

        if (profile is null)
        {
            return NotFound(new
            {
                message = "Profil pharmacien introuvable."
            });
        }

        return Ok(profile);
    }

    // Modifier le profil du pharmacien connecté
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdatePharmacistProfileRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var profile = await _pharmacistService.UpdateProfileAsync(
            userId,
            request
        );

        if (profile is null)
        {
            return NotFound(new
            {
                message = "Profil pharmacien introuvable."
            });
        }

        return Ok(new
        {
            message = "Profil pharmacien modifié avec succès.",
            profile
        });
    }
}
