
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.DTOs;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize(Roles = "PATIENT")]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    // ==========================================
    // 1. INITIATE PAYMENT
    // POST: api/payments/appointments/{appointmentId}/initiate
    // ==========================================

    [HttpPost("appointments/{appointmentId:int}/initiate")]
    public async Task<IActionResult> InitiatePayment(int appointmentId)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            var result = await _paymentService.InitiateAsync(
                appointmentId,
                userId);

            return Ok(new
            {
                message = "Payment initiated successfully.",
                payment = result
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ==========================================
    // 2. SIMULATE PAYMENT
    // POST: api/payments/{paymentId}/simulate
    // ==========================================

    [HttpPost("{paymentId:int}/simulate")]
    public async Task<IActionResult> SimulatePayment(
        int paymentId,
        [FromBody] SimulatePaymentRequest request)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            var result = await _paymentService.SimulateAsync(
                paymentId,
                userId,
                request.Success);

            return Ok(new
            {
                message = request.Success
                    ? "Simulated payment successful."
                    : "Simulated payment failed.",
                payment = result
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    // ==========================================
    // 3. GET PAYMENT BY APPOINTMENT
    // GET: api/payments/appointments/{appointmentId}
    // ==========================================

    [HttpGet("appointments/{appointmentId:int}")]
    public async Task<IActionResult> GetByAppointment(
        int appointmentId)
    {
        var userId = GetUserId();

        if (userId == null)
            return Unauthorized();

        try
        {
            var payment = await _paymentService.GetByAppointmentAsync(
                appointmentId,
                userId);

            if (payment == null)
            {
                return NotFound(new
                {
                    message = "No payment found for this appointment."
                });
            }

            return Ok(new { payment });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    // ==========================================
    // GET AUTHENTICATED USER ID
    // ==========================================

    private string? GetUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
    }
}
