using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.Admin.Audit.Dtos;
using Auth.Application.Common;
using Auth.Application.Common.Dtos;
using Auth.Domain.Audit;
using Auth.Domain.Users;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Auth.Application.Admin.Audit.ListAuditEvents;

public sealed class ListAuditEventsQueryHandler(IAuthDbContext db, ITenantContext tenant)
    : IQueryHandler<ListAuditEventsQuery, PagedResponse<AuthAuditEventResponse>>
{
    public async Task<Result<PagedResponse<AuthAuditEventResponse>>> Handle(
        ListAuditEventsQuery query,
        CancellationToken cancellationToken)
    {
        int page = query.Page < 1 ? 1 : query.Page;
        int pageSize = query.PageSize is < 1 or > 200 ? 50 : query.PageSize;
        TenantId tenantId = tenant.TenantId;

        IQueryable<AuthAuditEvent> q = db.AuditEvents.Where(e => e.TenantId == tenantId);

        if (query.UserId is { } rawUserId)
        {
            var userId = UserId.From(rawUserId);
            q = q.Where(e => e.UserId == userId);
        }

        if (query.EventType is { } eventType)
        {
            q = q.Where(e => e.EventType == eventType);
        }

        if (query.From is { } from)
        {
            q = q.Where(e => e.OccurredAt >= from);
        }

        if (query.To is { } to)
        {
            q = q.Where(e => e.OccurredAt <= to);
        }

        int total = await q.CountAsync(cancellationToken);

        // Nullable typed id (UserId?): materialize whole, unwrap in memory.
        List<AuthAuditEvent> rows = await q
            .OrderByDescending(e => e.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        List<AuthAuditEventResponse> items =
        [
            .. rows.Select(e => new AuthAuditEventResponse(
                e.Id.Value,
                e.UserId?.Value,
                e.EventType,
                e.Ip,
                e.UserAgent,
                e.Detail,
                e.OccurredAt)),
        ];

        return new PagedResponse<AuthAuditEventResponse>(items, page, pageSize, total);
    }
}
