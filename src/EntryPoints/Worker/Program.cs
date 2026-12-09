using Infra;
using Infra.Extensions;
using Infra.Observability;
using Serilog;
using Worker.Messaging;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Configuration.MapEnvironmentVariables();

builder.Services.AddSerilog((services, loggerConfig) =>
    loggerConfig.ReadFrom.Configuration(builder.Configuration));

// Database only: AddInfrastructure also wires HTTP introspection auth, which needs Auth:Authority
// and makes no sense for a host without HTTP endpoints (it crashed this host at startup).
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddInfrastructureMessaging(builder.Configuration);
builder.Services.AddOpenTelemetryObservability(builder.Configuration, serviceName: "Worker");

builder.Services.AddHostedService<SampleMessageConsumer>();

IHost host = builder.Build();
await host.RunAsync();
