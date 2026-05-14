using Fintech.Reconciliation.Infrastructure;
using Fintech.Reconciliation.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHostedService<S3TriggerWorker>();

var host = builder.Build();
host.Run();