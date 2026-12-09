using Auth.Domain.Users;
using SharedKernel;

namespace Auth.Domain.Audit;

/// <summary>
/// Append-only audit record. <see cref="Ip"/>, <see cref="UserAgent"/> and <see cref="Detail"/>
/// stay plain strings on purpose: an audit log records whatever arrived, and rejecting a malformed
/// value would lose the very evidence it exists to keep (allowlisted in ArchitectureTests).
/// </summary>
public sealed class AuthAuditEvent : Entity, ITenantOwned
{
    private AuthAuditEvent()
    {
    }

    public AuthAuditEventId Id { get; private set; }

    public TenantId TenantId { get; private set; }

    public UserId? UserId { get; private set; }

    public AuthAuditEventType EventType { get; private set; }

    public string Ip { get; private set; } = string.Empty;

    public string UserAgent { get; private set; } = string.Empty;

    public string Detail { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; private set; }

    public static AuthAuditEvent Record(
        TenantId tenantId,
        UserId? userId,
        AuthAuditEventType eventType,
        string ip,
        string userAgent,
        string detail)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        var auditEvent = new AuthAuditEvent
        {
            Id = AuthAuditEventId.New(),
            TenantId = tenantId,
            UserId = userId,
            EventType = eventType,
            Ip = ip,
            UserAgent = userAgent,
            Detail = detail,
            OccurredAt = now,
        };

        auditEvent.MarkCreated(now);

        return auditEvent;
    }
}
