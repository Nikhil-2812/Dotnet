using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Models.Notifications;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Notifications;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize]
public sealed class NotificationsController : Controller
{
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;

    public NotificationsController(INotificationService notificationService, IEmailService emailService)
    {
        ArgumentNullException.ThrowIfNull(notificationService);
        ArgumentNullException.ThrowIfNull(emailService);
        _notificationService = notificationService;
        _emailService = emailService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool? unreadOnly, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();
        var notificationsTask = _notificationService.GetForUserAsync(userId, unreadOnly, cancellationToken);
        var unreadCountTask = _notificationService.GetUnreadCountAsync(userId, cancellationToken);
        await Task.WhenAll(notificationsTask, unreadCountTask).ConfigureAwait(false);

        return View(new NotificationIndexViewModel
        {
            Notifications = notificationsTask.Result.Select(ToNotificationModel).ToList(),
            UnreadCount = unreadCountTask.Result,
            UnreadOnly = unreadOnly
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _notificationService.MarkAsReadAsync(GetCurrentUserId(), id, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Notification marked as read.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken = default)
    {
        await _notificationService.MarkAllAsReadAsync(GetCurrentUserId(), cancellationToken).ConfigureAwait(false);
        TempData["SuccessMessage"] = "All notifications marked as read.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _notificationService.DeleteAsync(GetCurrentUserId(), id, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Notification deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.TestEmail)]
    public IActionResult TestEmail() => View(new TestEmailViewModel());

    [HttpPost]
    [Authorize(Policy = PermissionCodes.TestEmail)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestEmail(
        TestEmailViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _emailService.SendAsync(
                new EmailMessage
                {
                    To = model.To,
                    Subject = model.Subject,
                    Body = model.Body
                },
                cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Test email stored by the in-memory provider.";
            return RedirectToAction(nameof(SentEmails));
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.TestEmail)]
    public async Task<IActionResult> SentEmails(CancellationToken cancellationToken = default)
    {
        var emails = await _emailService.GetSentAsync(cancellationToken).ConfigureAwait(false);
        return View(emails.Select(ToEmailModel).ToList());
    }

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && userId > 0
            ? userId
            : throw new InvalidOperationException("Your authenticated user ID is unavailable.");
    }

    private static NotificationListItemViewModel ToNotificationModel(NotificationSummary notification) => new()
    {
        Id = notification.Id,
        Title = notification.Title,
        Message = notification.Message,
        Type = notification.Type,
        IsRead = notification.IsRead,
        CreatedAt = notification.CreatedAt
    };

    private static SentEmailListItemViewModel ToEmailModel(EmailMessage email) => new()
    {
        Id = email.Id,
        To = email.To,
        Subject = email.Subject,
        Body = email.Body,
        SentAt = email.SentAt
    };
}
