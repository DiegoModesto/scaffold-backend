using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Auth.API.Authentication;
using Auth.API.Telemetry;
using Auth.Application.Abstractions.Data;
using Auth.Application.Abstractions.Identity;
using Auth.Application.Abstractions.Messaging;
using Auth.Application.Tenants.Dtos;
using Auth.Application.Tenants.Resolve;
using Auth.Application.Users.SyncEntra;
using Auth.Domain.Audit;
using Auth.Domain.Permissions;
using Auth.Domain.Users;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Authentication;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using SharedKernel;

namespace Auth.API.Endpoints.Authorize;

internal sealed class AuthorizeEndpoint : IEndpoint
{
    private const int MaxUserAgentLength = 500;
    private const int MaxIpLength = 45;

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapMethods("/connect/authorize", ["GET", "POST"], AuthorizeAsync);
    }

    private static async Task<IResult> AuthorizeAsync(
        HttpContext http,
        IQueryHandler<ResolveTenantQuery, ResolveTenantResponse> resolveTenant,
        ICommandHandler<SyncEntraUserCommand, Guid> syncUser,
        IPermissionResolver permissions,
        IAuthDbContext db,
        CancellationToken ct)
    {
        using Activity? activity = AuthActivitySource.Instance.StartActivity("Authorize");

        OpenIddictRequest request = http.GetOpenIddictServerRequest()
            ?? throw new InvalidOperationException("OpenIddict server request not available.");

        AuthenticateResult entra = await http.AuthenticateAsync(EntraAuthenticationExtensions.SchemeName);
        if (!entra.Succeeded)
        {
            return Results.Challenge(
                new AuthenticationProperties
                {
                    RedirectUri = http.Request.Path + http.Request.QueryString
                },
                [EntraAuthenticationExtensions.SchemeName]);
        }

        ClaimsPrincipal principal = entra.Principal;
        string? tidStr = principal.FindFirstValue("tid");
        string? oidStr = principal.FindFirstValue("oid");
        string? email = principal.FindFirstValue("preferred_username")
                     ?? principal.FindFirstValue("email")
                     ?? principal.FindFirstValue(ClaimTypes.Email);
        string displayName = principal.FindFirstValue("name") ?? email ?? "unknown";

        string ip = Truncate(http.Connection.RemoteIpAddress?.ToString() ?? string.Empty, MaxIpLength);
        string userAgent = Truncate(http.Request.Headers.UserAgent.ToString(), MaxUserAgentLength);

        if (!Guid.TryParse(tidStr, out Guid tid)
         || !Guid.TryParse(oidStr, out Guid oid)
         || string.IsNullOrWhiteSpace(email))
        {
            await WriteAuditAsync(db, Guid.Empty, null,
                AuthAuditEventType.LoginFailed, ip, userAgent,
                JsonSerializer.Serialize(new { reason = "invalid_entra_claims" }), ct);
            return Results.Forbid();
        }

        activity?.SetTag("entra.tid", tid);
        activity?.SetTag("entra.oid", oid);

        var tenantR = await resolveTenant.Handle(new ResolveTenantQuery(tid), ct);
        if (tenantR.IsFailure)
        {
            await WriteAuditAsync(db, Guid.Empty, null,
                AuthAuditEventType.LoginFailed, ip, userAgent,
                JsonSerializer.Serialize(new { reason = tenantR.Error.Code }), ct);
            return Results.Forbid();
        }

        activity?.SetTag("tenant.id", tenantR.Value.Id);

        var userR = await syncUser.Handle(
            new SyncEntraUserCommand(tenantR.Value.Id, oid, email, displayName), ct);
        if (userR.IsFailure)
        {
            await WriteAuditAsync(db, tenantR.Value.Id, null,
                AuthAuditEventType.LoginFailed, ip, userAgent,
                JsonSerializer.Serialize(new { reason = userR.Error.Code }), ct);
            return Results.Forbid();
        }

        activity?.SetTag("user.id", userR.Value);

        var permsR = await permissions.ResolveAsync(
            TenantId.From(tenantR.Value.Id),
            UserId.From(userR.Value),
            ct);
        IReadOnlyCollection<PermissionCode> perms = permsR.IsSuccess ? permsR.Value : [];

        var identity = new ClaimsIdentity(
            authenticationType: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme,
            nameType: OpenIddictConstants.Claims.Name,
            roleType: OpenIddictConstants.Claims.Role);

        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Subject, userR.Value.ToString()));
        identity.AddClaim(new Claim("tenant_id", tenantR.Value.Id.ToString()));
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Email, email));
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Name, displayName));
        foreach (PermissionCode p in perms)
        {
            identity.AddClaim(new Claim("permission", p.Value));
        }

        foreach (Claim claim in identity.Claims)
        {
            claim.SetDestinations(
                OpenIddictConstants.Destinations.AccessToken,
                OpenIddictConstants.Destinations.IdentityToken);
        }

        var claimsPrincipal = new ClaimsPrincipal(identity);
        claimsPrincipal.SetScopes(request.GetScopes());

        await WriteAuditAsync(db, tenantR.Value.Id, userR.Value,
            AuthAuditEventType.LoginSucceeded, ip, userAgent,
            JsonSerializer.Serialize(new { email }), ct);

        return Results.SignIn(
            claimsPrincipal,
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static string Truncate(string s, int max) => s.Length > max ? s[..max] : s;

    private static async Task WriteAuditAsync(
        IAuthDbContext db,
        Guid tenantId,
        Guid? userId,
        AuthAuditEventType eventType,
        string ip,
        string userAgent,
        string detail,
        CancellationToken ct)
    {
        db.AuditEvents.Add(AuthAuditEvent.Record(
            TenantId.From(tenantId),
            userId is { } uid ? UserId.From(uid) : null,
            eventType,
            ip,
            userAgent,
            detail));
        await db.SaveChangesAsync(ct);
    }
}
