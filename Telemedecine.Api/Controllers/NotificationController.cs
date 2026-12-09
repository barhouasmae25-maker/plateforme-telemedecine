
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Telemedecine.Api.Services.Interfaces;

namespace Telemedecine.Api.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Roles = "PATIENT")]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationController(
        INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    // Récupérer toutes les notifications du patient connecté
    [HttpGet]
    public async Task<IActionResult> GetMyNotifications()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var notifications =
            await _notificationService.GetMyNotificationsAsync(userId);

        return Ok(notifications);
    }

    // Nombre de notifications non lues
    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var count =
            await _notificationService.GetUnreadCountAsync(userId);

        return Ok(new { unreadCount = count });
    }

    // Marquer une notification comme lue
    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var result =
            await _notificationService.MarkAsReadAsync(id, userId);

        if (!result)
        {
            return NotFound(new
            {
                message = "Notification introuvable."
            });
        }

        return Ok(new
        {
            message = "Notification marquée comme lue."
        });
    }

    // Marquer toutes les notifications comme lues
    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var count =
            await _notificationService.MarkAllAsReadAsync(userId);

        return Ok(new
        {
            message = "Toutes les notifications ont été marquées comme lues.",
            updatedCount = count
        });
    }
}
