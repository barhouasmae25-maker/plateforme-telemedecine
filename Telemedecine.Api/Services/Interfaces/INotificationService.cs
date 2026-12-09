
using Telemedecine.Api.Models;

namespace Telemedecine.Api.Services.Interfaces;

public interface INotificationService
{
    Task<Notification> CreateAsync(
        string userId,
        string title,
        string message,
        string type,
        int? relatedEntityId = null);

    Task<List<Notification>> GetMyNotificationsAsync(
        string userId);

    Task<bool> MarkAsReadAsync(
        int notificationId,
        string userId);

    Task<int> GetUnreadCountAsync(string userId);

    Task<int> MarkAllAsReadAsync(string userId);
}
