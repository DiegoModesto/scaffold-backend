using AppHost;


// Local dev orchestration: `aspire run` from the repo root starts the infra containers and the six
// entrypoints, and opens the Aspire dashboard (logs, traces, metrics). compose.yaml is unchanged and
// remains the container path; run one or the other, not both (they share the HTTP host ports).
//
// Services are wired through the SAME environment variables compose.yaml uses (CLAUDE.md §9), so no
// entrypoint knows it runs under Aspire. Traces/metrics reach the dashboard because Aspire injects
// OTEL_EXPORTER_OTLP_ENDPOINT, which Infra.Observability already reads.

var builder = DistributedApplication.CreateBuilder(args);

// ---------------------------------------------------------------------------------------------------
// Dev-only secrets. Defaults match compose.yaml; override with `dotnet user-secrets set
// Parameters:<name> <value> --project src/AppHost`. Never reuse these values outside local dev.
// ---------------------------------------------------------------------------------------------------
var bffSecret = builder.AddParameter("openiddict-bff-secret", "dev-only-bff-secret-change-me", secret: true);
var webApiSecret = builder.AddParameter("openiddict-web-api-secret", "dev-only-web-api-secret-change-me", secret: true);
var gatewaySecret = builder.AddParameter("openiddict-gateway-secret", "dev-only-gateway-secret-change-me", secret: true);

// ---------------------------------------------------------------------------------------------------
// Infrastructure. Host ports are dynamic; services get addresses through references, so these
// containers never collide with a compose stack left running.
// ---------------------------------------------------------------------------------------------------
var postgres = builder.AddPostgres("postgres").WithDataVolume();
var appDb = postgres.AddDatabase("base-scaffold-db", databaseName: "base_scaffold");

// Separate server on purpose: Auth is its own bounded context with its own database (CLAUDE.md §11).
var authPostgres = builder.AddPostgres("auth-postgres").WithDataVolume();
var authDb = authPostgres.AddDatabase("auth-db", databaseName: "auth_db");

var redis = builder.AddRedis("redis");

var rabbitmq = builder.AddRabbitMQ("rabbitmq").WithManagementPlugin();
var rabbitTcp = rabbitmq.GetEndpoint("tcp");

var seq = builder.AddSeq("seq").WithDataVolume();
var seqUrl = seq.GetEndpoint("http");

// ---------------------------------------------------------------------------------------------------
// Entrypoints. HTTP services keep compose's FIXED host ports: the BFF redirect URI is seeded as
// http://localhost:5002/signin-oidc and the Auth.API issuer is http://localhost:5100.
// ---------------------------------------------------------------------------------------------------
var authApi = builder.AddDotnetProject("auth-api", "../EntryPoints/Auth.API/Auth.API.csproj", o => o.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5100)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("ConnectionStrings__AuthDb", authDb.Resource.ConnectionStringExpression)
    .WithEnvironment("Redis__ConnectionString", redis.Resource.ConnectionStringExpression)
    .WithEnvironment("OpenIddict__Issuer", "http://localhost:5100")
    .WithEnvironment("OpenIddict__DisableTransportSecurityRequirement", "true")
    .WithEnvironment("OPENIDDICT_BFF_SECRET", bffSecret)
    .WithEnvironment("OPENIDDICT_WEB_API_SECRET", webApiSecret)
    .WithEnvironment("OPENIDDICT_GATEWAY_SECRET", gatewaySecret)
    .WithEnvironment("NetSuite__SamlSigningCertificatePath",
        Path.GetFullPath(Path.Combine(builder.AppHostDirectory, "../EntryPoints/Auth.API/dev-certs/netsuite-saml.pfx")))
    .WaitFor(authDb)
    .WaitFor(redis);

var authUrl = authApi.GetEndpoint("http");

var webApi = builder.AddDotnetProject("web-api", "../EntryPoints/Web.API/Web.API.csproj", o => o.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5010)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("DB_CONNECTION_STRING", appDb.Resource.ConnectionStringExpression)
    .WithEnvironment("Auth__Authority", authUrl)
    .WithEnvironment("Auth__IntrospectionEndpoint", ReferenceExpression.Create($"{authUrl}/connect/introspect"))
    .WithEnvironment("Auth__IntrospectionClientId", "web-api")
    .WithEnvironment("Auth__IntrospectionClientSecret", webApiSecret)
    .WithEnvironment("Redis__ConnectionString", redis.Resource.ConnectionStringExpression)
    .WithEnvironment("IntrospectionCache__TtlSeconds", "30")
    .WithRabbitMq(rabbitmq, rabbitTcp)
    .WithEnvironment("Serilog__WriteTo__1__Args__ServerUrl", seqUrl)
    .WaitFor(appDb)
    .WaitFor(redis)
    .WaitFor(rabbitmq)
    .WaitFor(authApi);

var webApiUrl = webApi.GetEndpoint("http");

var gateway = builder.AddDotnetProject("gateway", "../EntryPoints/Gateway/Gateway.csproj", o => o.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5200)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Redis__ConnectionString", redis.Resource.ConnectionStringExpression)
    .WithEnvironment("Auth__Authority", authUrl)
    .WithEnvironment("Auth__IntrospectionEndpoint", ReferenceExpression.Create($"{authUrl}/connect/introspect"))
    .WithEnvironment("Auth__IntrospectionClientId", "gateway")
    .WithEnvironment("Auth__IntrospectionClientSecret", gatewaySecret)
    .WithEnvironment("IntrospectionCache__TtlSeconds", "30")
    // Routes come from Gateway/appsettings.Development.json; only the destinations are rewired here.
    .WithEnvironment("ReverseProxy__Clusters__auth-cluster__Destinations__auth__Address", ReferenceExpression.Create($"{authUrl}/"))
    .WithEnvironment("ReverseProxy__Clusters__web-api-cluster__Destinations__web-api__Address", ReferenceExpression.Create($"{webApiUrl}/"))
    .WaitFor(redis)
    .WaitFor(authApi);

builder.AddDotnetProject("web-blazor", "../EntryPoints/Web.Blazor/Web.Blazor.csproj", o => o.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5002)
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithEnvironment("Auth__Authority", authUrl)
    .WithEnvironment("Auth__ClientId", "bff-blazor")
    .WithEnvironment("Auth__ClientSecret", bffSecret)
    .WithEnvironment("Redis__ConnectionString", redis.Resource.ConnectionStringExpression)
    .WithEnvironment("Gateway__BaseUrl", gateway.GetEndpoint("http"))
    .WithEnvironment("Serilog__WriteTo__1__Args__ServerUrl", seqUrl)
    .WaitFor(redis)
    .WaitFor(authApi)
    .WaitFor(gateway);

builder.AddDotnetProject("worker", "../EntryPoints/Worker/Worker.csproj", o => o.ExcludeLaunchProfile = true)
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithEnvironment("DB_CONNECTION_STRING", appDb.Resource.ConnectionStringExpression)
    .WithRabbitMq(rabbitmq, rabbitTcp)
    .WithEnvironment("Serilog__WriteTo__1__Args__ServerUrl", seqUrl)
    .WaitFor(appDb)
    .WaitFor(rabbitmq);

builder.AddDotnetProject("cronjobs", "../EntryPoints/CronJobs/CronJobs.csproj", o => o.ExcludeLaunchProfile = true)
    .WithEnvironment("DOTNET_ENVIRONMENT", "Development")
    .WithEnvironment("DB_CONNECTION_STRING", appDb.Resource.ConnectionStringExpression)
    .WithRabbitMq(rabbitmq, rabbitTcp)
    .WithEnvironment("Serilog__WriteTo__1__Args__ServerUrl", seqUrl)
    .WaitFor(appDb)
    .WaitFor(rabbitmq);

await builder.Build().RunAsync();
