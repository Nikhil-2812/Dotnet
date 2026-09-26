using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.ViewModels.Audit;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.AuditView)]
public sealed class AuditController : Controller
{
    private readonly IAuditService _auditService;

    public AuditController(IAuditService auditService)
    {
        ArgumentNullException.ThrowIfNull(auditService);
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? actorUserId,
        string? actionFilter,
        string? entityType,
        int? entityId,
        DateTime? fromDate,
        DateTime? toDate,
        bool? succeeded,
        CancellationToken cancellationToken = default)
    {
        if (fromDate is not null)
        {
            fromDate = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
        }

        if (toDate is not null)
        {
            toDate = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc);
        }

        try
        {
            var records = await _auditService.QueryAsync(
                new AuditQueryCriteria
                {
                    ActorUserId = actorUserId,
                    Action = actionFilter,
                    EntityType = entityType,
                    EntityId = entityId,
                    FromUtc = fromDate,
                    ToUtc = toDate,
                    Succeeded = succeeded
                },
                cancellationToken).ConfigureAwait(false);

            return View(new AuditIndexViewModel
            {
                Entries = records.Select(ToListItem).ToList(),
                ActorUserId = actorUserId,
                ActionFilter = actionFilter,
                EntityType = entityType,
                EntityId = entityId,
                FromDate = fromDate?.ToLocalTime().Date,
                ToDate = toDate?.ToLocalTime().Date,
                Succeeded = succeeded
            });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(new AuditIndexViewModel
            {
                ActorUserId = actorUserId,
                ActionFilter = actionFilter,
                EntityType = entityType,
                EntityId = entityId,
                FromDate = fromDate?.ToLocalTime().Date,
                ToDate = toDate?.ToLocalTime().Date,
                Succeeded = succeeded
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var record = await _auditService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
            return record is null ? NotFound() : View(ToDetailsModel(record));
        }
        catch (ArgumentException)
        {
            return NotFound();
        }
    }

    private static AuditListItemViewModel ToListItem(AuditRecord record) => new()
    {
        Id = record.Id,
        ActorUserId = record.ActorUserId,
        Action = record.Action,
        EntityType = record.EntityType,
        EntityId = record.EntityId,
        Timestamp = record.Timestamp,
        Description = record.Description,
        IpAddress = record.IpAddress,
        Succeeded = record.Succeeded,
        FailureReason = record.FailureReason
    };

    private static AuditDetailsViewModel ToDetailsModel(AuditRecord record) => new()
    {
        Id = record.Id,
        ActorUserId = record.ActorUserId,
        Action = record.Action,
        EntityType = record.EntityType,
        EntityId = record.EntityId,
        Timestamp = record.Timestamp,
        Description = record.Description,
        IpAddress = record.IpAddress,
        Succeeded = record.Succeeded,
        CorrelationId = record.CorrelationId,
        FailureReason = record.FailureReason
    };
}