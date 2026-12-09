
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/prescriptions")]
[Authorize]
public class PrescriptionController : ControllerBase
{
    private readonly IPrescriptionService _prescriptionService;

    public PrescriptionController(
        IPrescriptionService prescriptionService)
    {
        _prescriptionService = prescriptionService;
    }

    // POST: api/prescriptions
    [HttpPost]
    [Authorize(Roles = "MEDECIN")]
    public async Task<IActionResult> Create(
        [FromBody] CreatePrescriptionRequest request)
    {
        var doctorUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(doctorUserId))
            return Unauthorized();

        try
        {
            var result = await _prescriptionService.CreateAsync(
                request,
                doctorUserId);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // GET: api/prescriptions/doctor
    [HttpGet("doctor")]
    [Authorize(Roles = "MEDECIN")]
    public async Task<IActionResult> GetMyDoctorPrescriptions()
    {
        var doctorUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(doctorUserId))
            return Unauthorized();

        var result =
            await _prescriptionService.GetByDoctorAsync(doctorUserId);

        return Ok(result);
    }

    // GET: api/prescriptions/patient
    [HttpGet("patient")]
    [Authorize(Roles = "PATIENT")]
    public async Task<IActionResult> GetMyPatientPrescriptions()
    {
        var patientUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(patientUserId))
            return Unauthorized();

        var result =
            await _prescriptionService.GetByPatientAsync(patientUserId);

        return Ok(result);
    }

    // GET: api/prescriptions/pharmacist
    [HttpGet("pharmacist")]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> GetForPharmacist()
    {
        var result =
            await _prescriptionService.GetForPharmacistAsync();

        return Ok(result);
    }

    // POST: api/prescriptions/{id}/dispense
    [HttpPost("{id:int}/dispense")]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> Dispense(int id)
    {
        var pharmacistUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(pharmacistUserId))
            return Unauthorized();

        try
        {
            var result = await _prescriptionService.DispenseAsync(
                id,
                pharmacistUserId);

            return Ok(new
            {
                message = "Ordonnance délivrée avec succès.",
                prescription = result
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET: api/prescriptions/dispensing-history
    [HttpGet("dispensing-history")]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> GetDispensingHistory()
    {
        var pharmacistUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(pharmacistUserId))
            return Unauthorized();

        try
        {
            var result =
                await _prescriptionService.GetDispensingHistoryAsync(
                    pharmacistUserId);

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // GET: api/prescriptions/dispensing-history/{id}
    [HttpGet("dispensing-history/{id:int}")]
    [Authorize(Roles = "PHARMACIEN")]
    public async Task<IActionResult> GetDispensingDetails(int id)
    {
        var pharmacistUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(pharmacistUserId))
            return Unauthorized();

        try
        {
            var result =
                await _prescriptionService.GetDispensingDetailsAsync(
                    id,
                    pharmacistUserId);

            if (result == null)
            {
                return NotFound(new
                {
                    message = "Délivrance introuvable."
                });
            }

            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // POST: api/prescriptions/{id}/sign
    [HttpPost("{id:int}/sign")]
    [Authorize(Roles = "MEDECIN")]
    public async Task<IActionResult> SignPrescription(int id)
    {
        var doctorUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(doctorUserId))
            return Unauthorized();

        try
        {
            var result = await _prescriptionService.SignAsync(
                id,
                doctorUserId);

            return Ok(new
            {
                message = "Ordonnance signée avec succès.",
                prescription = result
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    // GET: api/prescriptions/{id}/verify
    // Vérification protégée par authentification.
    [HttpGet("{id:int}/verify")]
    [Authorize(Roles = "MEDECIN,PATIENT,PHARMACIEN")]
    public async Task<IActionResult> VerifyPrescription(int id)
    {
        try
        {
            var isValid =
                await _prescriptionService.VerifySignatureAsync(id);

            return Ok(new
            {
                prescriptionId = id,
                isValid,
                message = isValid
                    ? "La signature numérique est valide."
                    : "La signature est absente ou invalide."
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    // GET: api/prescriptions/{id}/public-verify
    // Vérification publique depuis le QR Code, sans Login.
    [AllowAnonymous]
    [HttpGet("{id:int}/public-verify")]
    public async Task<IActionResult> PublicVerifyPrescription(int id)
    {
        try
        {
            var isValid =
                await _prescriptionService.VerifySignatureAsync(id);

            return Ok(new
            {
                prescriptionId = id,
                isValid,
                message = isValid
                    ? "La signature numérique est valide."
                    : "La signature est absente ou invalide."
            });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new
            {
                prescriptionId = id,
                isValid = false,
                message = "Ordonnance introuvable."
            });
        }
        catch (InvalidOperationException)
        {
            return Ok(new
            {
                prescriptionId = id,
                isValid = false,
                message = "La signature est absente ou invalide."
            });
        }
    }

    // GET: api/prescriptions/{id}/pdf
    // Téléchargement PDF par le patient propriétaire.
    [HttpGet("{id:int}/pdf")]
    [Authorize(Roles = "PATIENT")]
    public async Task<IActionResult> DownloadPrescriptionPdf(int id)
    {
        var patientUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(patientUserId))
            return Unauthorized();

        try
        {
            var pdf = await _prescriptionService
                .GeneratePrescriptionPdfAsync(id, patientUserId);

            if (pdf == null)
            {
                return NotFound(new
                {
                    message = "Ordonnance introuvable."
                });
            }

            Response.Headers["Cache-Control"] = "no-store";

            return File(
                pdf,
                "application/pdf",
                $"ordonnance-{id}.pdf");
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }
}
