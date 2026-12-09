// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NBB.Contracts.Application;
using NBB.Contracts.ReadModel.Data;
using NBB.Contracts.WriteModel.Data;
using NBB.Domain;
using NBB.Messaging.Host;
using OpenTelemetry.Metrics;
using System;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped)
    .AddMediatorIntegration();

// Serialization:UseSystemTextJson switches messages, events and process stream ids from the backward compatible
// Newtonsoft.Json serializers to System.Text.Json
var useSystemTextJson = builder.Configuration.GetValue<bool>("Serialization:UseSystemTextJson");
var transport = builder.Configuration.GetValue("Messaging:Transport", "JetStream");
if (transport.Equals("JetStream", StringComparison.InvariantCultureIgnoreCase))
{
    builder.Services
        .AddMessageBus(o => { if (useSystemTextJson) o.UseSystemTextSerializer(); })
        .AddJetStreamTransport(builder.Configuration)
        .UseTopicResolutionBackwardCompatibility(builder.Configuration);
}
else if (transport.Equals("Rusi", StringComparison.InvariantCultureIgnoreCase))
{
    builder.Services
        .AddMessageBus(o => { if (useSystemTextJson) o.UseSystemTextSerializer(); })
        .AddRusiTransport(builder.Configuration)
        .UseTopicResolutionBackwardCompatibility(builder.Configuration);
}
else
{
    throw new Exception($"Messaging:Transport={transport} not supported");
}

builder.Services.AddContractsWriteModelDataAccess();
builder.Services.AddContractsReadModelDataAccess();

builder.Services.AddEventStore(es =>
{
    if (useSystemTextJson)
        es.UseSystemTextJson(o => o.Converters.Add(new SystemTextJsonSingleValueObjectConverter()));
    else
        es.UseNewtownsoftJson(new SingleValueObjectConverter());
    es.UseAdoNetEventRepository(o => o.FromConfiguration());
});

builder.Services.AddMessagingHost(
    builder.Configuration,
    hostBuilder => hostBuilder
    .Configure(configBuilder => configBuilder
        .AddSubscriberServices(subscriberBuilder => subscriberBuilder
            .FromMediatorHandledCommands().AddAllClasses())
        .WithOptions(optionsBuilder => optionsBuilder
            .ConfigureTransport(transportOptions => transportOptions with { MaxConcurrentMessages = 2 }))
        .UsePipeline(pipelineBuilder => pipelineBuilder
            .UseCorrelationMiddleware()
            .UseExceptionHandlingMiddleware()
            .UseDefaultResiliencyMiddleware()
            .UseMediatorMiddleware()
        )
    )
);

builder.Services.AddOpenTelemetry()
    .WithMetrics(metrics => metrics
        .AddMeter(ContractDomainMetrics.InstrumentationName)
        .AddInstrumentation<ContractDomainMetrics>());

var host = builder.Build();

await host.RunAsync();
