
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Telemedecine.Api.Models;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "ADMIN")]
public class AdminController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IAdminProfessionalService _adminProfessionalService;

    public AdminController(
        UserManager<AppUser> userManager,
        IAdminProfessionalService adminProfessionalService)
    {
        _userManager = userManager;
        _adminProfessionalService = adminProfessionalService;
    }

    // GET: api/admin/users
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderByDescending(user => user.CreatedAt)
            .ToListAsync();

        var result = new List<object>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            result.Add(new
            {
                id = user.Id,
                firstName = user.FirstName,
                lastName = user.LastName,
                email = user.Email,
                userName = user.UserName,
                phoneNumber = user.PhoneNumber,
                role = roles.FirstOrDefault() ?? string.Empty,
                roles,
                isActive = user.IsActive,
                isProfessionalApproved = user.IsProfessionalApproved,
                createdAt = user.CreatedAt
            });
        }

        return Ok(result);
    }

    // PUT: api/admin/users/{id}/status
    [HttpPut("users/{id}/status")]
    public async Task<IActionResult> UpdateUserStatus(
        string id,
        [FromBody] UpdateUserStatusRequest request)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound(new
            {
                message = "Utilisateur introuvable."
            });
        }

        var currentUserId =
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (user.Id == currentUserId && !request.IsActive)
        {
            return BadRequest(new
            {
                message = "Vous ne pouvez pas désactiver votre propre compte."
            });
        }

        user.IsActive = request.IsActive;

        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Impossible de modifier le statut du compte.",
                errors = result.Errors.Select(error => error.Description)
            });
        }

        return Ok(new
        {
            message = request.IsActive
                ? "Compte activé avec succès."
                : "Compte désactivé avec succès.",
            id = user.Id,
            isActive = user.IsActive
        });
    }

    // PUT: api/admin/users/{id}/approve-professional
    [HttpPut("users/{id}/approve-professional")]
    public async Task<IActionResult> ApproveProfessional(string id)
    {
        var result =
            await _adminProfessionalService.ApproveProfessionalAsync(id);

        if (!result.Success)
        {
            return StatusCode(result.StatusCode, new
            {
                message = result.Message,
                errors = result.Errors
            });
        }

        return Ok(new
        {
            message = result.Message,
            id,
            isProfessionalApproved = true
        });
    }
}

public class UpdateUserStatusRequest
{
    public bool IsActive { get; set; }
}
