using CronJobs;
using CronJobs.Jobs;
using Infra;
using Infra.Extensions;
using Infra.Observability;
using Serilog;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Configuration.MapEnvironmentVariables();

builder.Services.AddSerilog((services, loggerConfig) =>
    loggerConfig.ReadFrom.Configuration(builder.Configuration));

// Database only: AddInfrastructure also wires HTTP introspection auth, which needs Auth:Authority
// and makes no sense for a host without HTTP endpoints (it crashed this host at startup).
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddInfrastructureMessaging(builder.Configuration);
builder.Services.AddOpenTelemetryObservability(builder.Configuration, serviceName: "CronJobs");

builder.Services.Configure<CronJobsOptions>(builder.Configuration.GetSection("CronJobs"));

builder.Services.AddHostedService<SampleCronJob>();
builder.Services.AddHostedService<SamplePollingJob>();

IHost host = builder.Build();
await host.RunAsync();
