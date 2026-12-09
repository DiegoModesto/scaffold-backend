using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Auth.Application.Abstractions.Crypto;
using Auth.Application.Abstractions.Tenancy;
using Auth.Application.NetSuite.Dtos;
using Auth.Domain.M2MClients;
using Auth.Domain.Permissions;
using Auth.Domain.Roles;
using Auth.Domain.Tenants;
using Auth.Domain.Users;
using Auth.Infra.Database;
using Auth.Infra.Database.Joins;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using OpenIddict.Server.AspNetCore;
using SharedKernel;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Auth.API.IntegrationTests.Infrastructure;

/// <summary>
/// Integration test fixture that boots the Auth.API behind a real Postgres + Redis pair
/// (via Testcontainers) and a WireMock-faked Entra ID. Migrations are applied during
/// <see cref="InitializeAsync"/> so each fixture instance starts from a fresh schema.
/// </summary>
public sealed class AuthWebApplicationFactory : WebApplicationFactory<Auth.API.Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("auth_db")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine")
        .Build();

    private WireMockServer _entra = null!;
    private RSA _testRsa = null!;
    private RsaSecurityKey _testSigningKey = null!;
    private SigningCredentials _testSigningCredentials = null!;

    public WireMockServer Entra => _entra;
    public string EntraBaseUrl => _entra.Url ?? throw new InvalidOperationException("WireMock not started");

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await _redis.StartAsync();

        // Mirror connection settings into env vars so Auth.Infra picks them up regardless of
        // when ConfigureAppConfiguration is layered into the host pipeline. ASP.NET Core's
        // configuration provider order makes env vars beat appsettings*.json, which is what
        // we want to override the dev defaults baked into appsettings.Development.json.
        Environment.SetEnvironmentVariable("ConnectionStrings__AuthDb", _postgres.GetConnectionString());
        Environment.SetEnvironmentVariable(
            "Redis__ConnectionString",
            $"{_redis.GetConnectionString()},abortConnect=false");
        Environment.SetEnvironmentVariable("OpenIddict__UseEphemeralKeys", "true");

        _testRsa = RSA.Create(2048);
        _testSigningKey = new RsaSecurityKey(_testRsa) { KeyId = "test-key-1" };
        _testSigningCredentials = new SigningCredentials(_testSigningKey, SecurityAlgorithms.RsaSha256);

        _entra = WireMockServer.Start();
        StubEntraDiscovery();
        StubEntraJwks();
        StubEntraAuthorizeRedirect();
        StubEntraTokenDefault();

        // Build the schema BEFORE the WebApplicationFactory boots its host (and triggers
        // PermissionSeedHostedService / OpenIddictClientSeedHostedService). We use a tiny
        // standalone service provider that mirrors AuthDbContext's registration plus
        // OpenIddict's EF Core integration so the model contains both our entities AND
        // OpenIddict's. We run MigrateAsync (not EnsureCreated) so the test path matches
        // the production-ish path Auth.API runs on Development startup — both are
        // migration-driven and idempotent against an already-migrated database.
        await EnsureSchemaStandaloneAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        _entra.Stop();
        _entra.Dispose();
        _testRsa.Dispose();
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, cfg) =>
        {
            cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AuthDb"] = _postgres.GetConnectionString(),
                // abortConnect=false lets StackExchange.Redis keep retrying briefly while the
                // Testcontainers Redis is finishing its boot handshake.
                ["Redis:ConnectionString"] = $"{_redis.GetConnectionString()},abortConnect=false",
                ["Entra:Authority"] = $"{EntraBaseUrl}/v2.0/",
                ["Entra:ClientId"] = "test-client",
                ["Entra:ClientSecret"] = "test-secret",
                // Permissive logging for diagnostics if a test fails.
                ["Logging:LogLevel:Default"] = "Warning",
            });
        });

        builder.ConfigureServices(services =>
        {
            // Make the Entra OIDC handler tolerate an http metadata endpoint and pull
            // discovery from our WireMock server. We disable HTTPS metadata enforcement
            // because the WireMock server only listens on http.
            services.PostConfigure<OpenIdConnectOptions>("Entra", opt =>
            {
                opt.MetadataAddress = $"{EntraBaseUrl}/v2.0/.well-known/openid-configuration";
                opt.RequireHttpsMetadata = false;
                opt.BackchannelHttpHandler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
                };
            });

            // The TestServer speaks HTTP. Disable OpenIddict's transport-security gate so
            // /connect/token et al. accept the in-memory http requests.
            services.PostConfigure<OpenIddictServerAspNetCoreOptions>(opt =>
            {
                opt.DisableTransportSecurityRequirement = true;
            });

            // Register a test authentication scheme used by admin-endpoint integration tests
            // to inject permission claims via headers without going through OpenIddict. The
            // matching policy provider rebinds permission:* policies to this scheme.
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                    TestAuthHandler.SchemeName, _ => { });

            services.RemoveAll<IAuthorizationPolicyProvider>();
            services.AddSingleton<IAuthorizationPolicyProvider, TestPermissionPolicyProvider>();

            // Default stub for INetSuiteSamlSigner so the DI graph validates even before
            // Auth.Infra registers a concrete implementation. Per-test overrides (via
            // WithWebHostBuilder) replace this with assertion-bearing stubs.
            services.RemoveAll<Auth.Application.NetSuite.InitiateSso.INetSuiteSamlSigner>();
            services.AddSingleton<Auth.Application.NetSuite.InitiateSso.INetSuiteSamlSigner>(
                new ThrowingNetSuiteSamlSigner());
        });
    }

    private async Task EnsureSchemaStandaloneAsync()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITenantContext>(new NoOpTenantContext());
        services.AddDbContext<AuthDbContext>(opt =>
        {
            opt.UseNpgsql(_postgres.GetConnectionString(),
                npg => npg.MigrationsHistoryTable("__ef_migrations_history", Schemas.Auth));
            opt.UseSnakeCaseNamingConvention();
        });

        // Wire OpenIddict EF Core so its entities appear in the model and migrations
        // referencing openiddict_* tables resolve correctly.
        services.AddOpenIddict()
            .AddCore(o => o.UseEntityFrameworkCore().UseDbContext<AuthDbContext>());

        await using ServiceProvider sp = services.BuildServiceProvider();
        using IServiceScope scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await db.Database.MigrateAsync();
    }

    private sealed class NoOpTenantContext : ITenantContext
    {
        public bool HasTenant => false;
        public TenantId TenantId => TenantId.From(Guid.Empty);
    }

    private sealed class ThrowingNetSuiteSamlSigner
        : Auth.Application.NetSuite.InitiateSso.INetSuiteSamlSigner
    {
        public SignedNetSuiteAssertion Sign(
            string netSuiteEmail, Guid userId, string? relayState) =>
            throw new InvalidOperationException(
                "ThrowingNetSuiteSamlSigner: tests must override INetSuiteSamlSigner via WithWebHostBuilder.");
    }

    // ---------- WireMock stubs ----------

    private void StubEntraDiscovery()
    {
        string baseUrl = EntraBaseUrl;
        var discovery = new
        {
            issuer = $"{baseUrl}/v2.0",
            authorization_endpoint = $"{baseUrl}/oauth2/v2.0/authorize",
            token_endpoint = $"{baseUrl}/oauth2/v2.0/token",
            jwks_uri = $"{baseUrl}/discovery/v2.0/keys",
            userinfo_endpoint = $"{baseUrl}/oidc/userinfo",
            end_session_endpoint = $"{baseUrl}/oauth2/v2.0/logout",
            response_types_supported = new[] { "code", "id_token", "code id_token" },
            subject_types_supported = new[] { "pairwise" },
            id_token_signing_alg_values_supported = new[] { "RS256" },
            scopes_supported = new[] { "openid", "profile", "email", "offline_access" },
            token_endpoint_auth_methods_supported = new[] { "client_secret_post", "client_secret_basic" },
            claims_supported = new[] { "sub", "iss", "aud", "exp", "iat", "tid", "oid", "email", "name", "preferred_username" },
        };

        _entra
            .Given(Request.Create().WithPath("/v2.0/.well-known/openid-configuration").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(discovery));
    }

    private void StubEntraJwks()
    {
        RSAParameters p = _testRsa.ExportParameters(includePrivateParameters: false);
        var jwks = new
        {
            keys = new object[]
            {
                new
                {
                    kty = "RSA",
                    use = "sig",
                    kid = _testSigningKey.KeyId,
                    alg = "RS256",
                    n = Base64UrlEncoder.Encode(p.Modulus!),
                    e = Base64UrlEncoder.Encode(p.Exponent!),
                },
            },
        };

        _entra
            .Given(Request.Create().WithPath("/discovery/v2.0/keys").UsingGet())
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(jwks));
    }

    private void StubEntraAuthorizeRedirect()
    {
        // The OIDC handler will redirect the user to /oauth2/v2.0/authorize. We immediately
        // bounce back to Auth.API's /signin-entra callback with a synthetic code+state.
        // Tests that rely on a different identity should call StubEntraUserLogin first.
        _entra
            .Given(Request.Create().WithPath("/oauth2/v2.0/authorize").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode((int)HttpStatusCode.Found)
                .WithTransformer()
                .WithHeader("Location", "{{request.query.redirect_uri}}?code=fake-code&state={{request.query.state}}"));
    }

    private void StubEntraTokenDefault()
    {
        // Default identity: random oid+tid+email. Tests that need a specific user should
        // call StubEntraUserLogin explicitly to override this stub.
        StubEntraTokenInternal(
            oid: Guid.NewGuid(),
            tid: Guid.NewGuid(),
            email: "default@example.com",
            name: "Default Test User");
    }

    private void StubEntraTokenInternal(Guid oid, Guid tid, string email, string name)
    {
        string idToken = IssueIdToken(oid, tid, email, name);
        var token = new
        {
            token_type = "Bearer",
            scope = "openid profile email",
            expires_in = 3600,
            access_token = "fake-entra-access-token",
            id_token = idToken,
        };

        _entra
            .Given(Request.Create().WithPath("/oauth2/v2.0/token").UsingPost())
            .AtPriority(1)
            .RespondWith(Response.Create().WithStatusCode(200).WithBodyAsJson(token));
    }

    /// <summary>
    /// Configure WireMock so the next federated login flow yields an id_token with the
    /// supplied identity claims. Subsequent calls override previous stubs.
    /// </summary>
    public void StubEntraUserLogin(Guid oid, Guid tid, string email, string name = "Test User")
    {
        StubEntraTokenInternal(oid, tid, email, name);
    }

    private string IssueIdToken(Guid oid, Guid tid, string email, string name)
    {
        var handler = new JwtSecurityTokenHandler();
        var now = DateTime.UtcNow;
        var token = handler.CreateJwtSecurityToken(
            issuer: $"{EntraBaseUrl}/v2.0",
            audience: "test-client",
            subject: new ClaimsIdentity([
                new Claim("sub", oid.ToString()),
                new Claim("oid", oid.ToString()),
                new Claim("tid", tid.ToString()),
                new Claim("email", email),
                new Claim("preferred_username", email),
                new Claim("name", name),
            ]),
            notBefore: now,
            expires: now.AddMinutes(60),
            issuedAt: now,
            signingCredentials: _testSigningCredentials);
        return handler.WriteToken(token);
    }

    // ---------- Seed helpers ----------

    public async Task<Tenant> SeedTenantAsync(
        Guid entraTenantId,
        string displayName = "Test Tenant",
        string redirectUri = "https://localhost/signin-oidc",
        bool active = true)
    {
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        Tenant tenant = Tenant.Create(EntraTenantId.From(entraTenantId), AuthTestValues.DisplayName(displayName), AuthTestValues.RedirectUri(redirectUri));
        if (!active)
        {
            tenant.Deactivate();
        }
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        return tenant;
    }

    public async Task<User> SeedUserAsync(
        Guid tenantId,
        Guid entraOid,
        string email,
        bool isPreProvisioned = false,
        bool isActive = true)
    {
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        User user = isPreProvisioned
            ? User.PreProvision(TenantId.From(tenantId), AuthTestValues.Email(email), AuthTestValues.DisplayName(email))
            : User.ProvisionFromEntra(TenantId.From(tenantId), EntraObjectId.From(entraOid), AuthTestValues.Email(email), AuthTestValues.DisplayName(email));

        if (!isActive && user.IsActive)
        {
            user.Disable();
        }

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task<Role> SeedRoleAsync(Guid tenantId, string name, params string[] permissionCodes)
    {
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        Role role = Role.Create(TenantId.From(tenantId), AuthTestValues.RoleName(name), $"{name} role");
        db.Roles.Add(role);
        await db.SaveChangesAsync();

        if (permissionCodes.Length == 0)
        {
            return role;
        }

        PermissionCode[] codes = [.. permissionCodes.Select(AuthTestValues.PermissionCode)];
        Permission[] perms = await db.Permissions
            .Where(p => codes.Contains(p.Code))
            .ToArrayAsync();

        foreach (Permission p in perms)
        {
            role.AssignPermission(p.Id);
        }

        await db.SaveChangesAsync();
        return role;
    }

    public async Task AssignRoleToUserAsync(Guid userId, Guid roleId)
    {
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

        var id = UserId.From(userId);
        User user = await db.Users.FirstAsync(u => u.Id == id);
        user.AssignRole(RoleId.From(roleId));
        await db.SaveChangesAsync();
    }

    public async Task<M2MClient> SeedM2MClientAsync(
        Guid tenantId,
        string clientId,
        string secret,
        params string[] scopes)
    {
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IClientSecretHasher>();

        M2MClient client = M2MClient.Register(
            TenantId.From(tenantId),
            AuthTestValues.ClientId(clientId),
            hasher.Hash(secret),
            AuthTestValues.DisplayName(clientId),
            scopes);
        db.M2MClients.Add(client);
        await db.SaveChangesAsync();

        // Mirror as an OpenIddict application so /connect/token can drive the
        // client_credentials flow through OpenIddict's permission gate.
        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        if (await manager.FindByClientIdAsync(clientId) is null)
        {
            var descriptor = new OpenIddictApplicationDescriptor
            {
                ClientId = clientId,
                ClientType = OpenIddictConstants.ClientTypes.Confidential,
                ClientSecret = secret,
                DisplayName = clientId,
                Permissions =
                {
                    OpenIddictConstants.Permissions.Endpoints.Token,
                    OpenIddictConstants.Permissions.Endpoints.Introspection,
                    OpenIddictConstants.Permissions.Endpoints.Revocation,
                    OpenIddictConstants.Permissions.GrantTypes.ClientCredentials,
                },
            };
            foreach (string s in scopes)
            {
                descriptor.Permissions.Add(OpenIddictConstants.Permissions.Prefixes.Scope + s);
            }
            await manager.CreateAsync(descriptor);
        }

        return client;
    }

    /// <summary>
    /// Configures an <see cref="HttpClient"/> with the test authentication headers so
    /// requests are accepted under the <c>TestScheme</c> and carry the supplied permission
    /// codes. Used by admin-endpoint integration tests.
    /// </summary>
    public HttpClient CreateAuthorizedClient(Guid tenantId, params string[] permissions)
    {
        HttpClient client = CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.TenantHeader, tenantId.ToString());
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserHeader, Guid.NewGuid().ToString());
        // Always send the header (even when permissions is empty) so the request is
        // authenticated; an empty header means "valid identity, zero permission claims",
        // which is the canonical setup for 403 tests. We use a sentinel "_" value that
        // the TestAuthHandler ignores so HttpClient doesn't strip the empty header.
        string headerValue = permissions.Length == 0 ? "_" : string.Join(',', permissions);
        client.DefaultRequestHeaders.Add(TestAuthHandler.PermissionsHeader, headerValue);
        return client;
    }

    public async Task DeactivateM2MClientAsync(string clientId)
    {
        using IServiceScope scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        ClientId id = AuthTestValues.ClientId(clientId);
        M2MClient client = await db.M2MClients.FirstAsync(c => c.ClientId == id);
        client.Deactivate();
        await db.SaveChangesAsync();
    }
}
