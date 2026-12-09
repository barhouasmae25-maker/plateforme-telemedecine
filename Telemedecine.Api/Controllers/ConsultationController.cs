
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/consultations")]
public class ConsultationController : ControllerBase
{
    private readonly IConsultationService _service;

    public ConsultationController(IConsultationService service)
    {
        _service = service;
    }

    private string? GetUserId()
    {
        return User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }

    // Patient : consulter le lien de sa consultation
    [HttpGet("patient/{appointmentId:int}")]
    [Authorize(Roles = "PATIENT")]
    public async Task<IActionResult> GetForPatient(int appointmentId)
    {
        var userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var result = await _service.GetForPatientAsync(
            userId,
            appointmentId);

        if (result == null)
            return NotFound(new
            {
                message = "Consultation introuvable ou non accessible."
            });

        return Ok(result);
    }

    // Médecin : consulter le lien de sa consultation
    [HttpGet("doctor/{appointmentId:int}")]
    [Authorize(Roles = "MEDECIN")]
    public async Task<IActionResult> GetForDoctor(int appointmentId)
    {
        var userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var result = await _service.GetForDoctorAsync(
            userId,
            appointmentId);

        if (result == null)
            return NotFound(new
            {
                message = "Consultation introuvable ou non accessible."
            });

        return Ok(result);
    }

    // Médecin : démarrer la consultation vidéo
    [HttpPost("{appointmentId:int}/start")]
    [Authorize(Roles = "MEDECIN")]
    public async Task<IActionResult> Start(int appointmentId)
    {
        var userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            var result = await _service.StartConsultationAsync(
                userId,
                appointmentId);

            if (result == null)
                return NotFound(new
                {
                    message = "Rendez-vous introuvable ou non accessible."
                });

            return Ok(new
            {
                message = "Consultation démarrée.",
                consultation = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }

    // Médecin : terminer la consultation
    [HttpPost("{appointmentId:int}/end")]
    [Authorize(Roles = "MEDECIN")]
    public async Task<IActionResult> End(int appointmentId)
    {
        var userId = GetUserId();

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        try
        {
            var result = await _service.EndConsultationAsync(
                userId,
                appointmentId);

            if (result == null)
                return NotFound(new
                {
                    message = "Consultation introuvable ou non accessible."
                });

            return Ok(new
            {
                message = "Consultation terminée.",
                consultation = result
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new
            {
                message = ex.Message
            });
        }
    }
}
