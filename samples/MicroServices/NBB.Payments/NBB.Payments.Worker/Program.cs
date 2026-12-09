// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NBB.Core.Abstractions;
using NBB.Data.Abstractions;
using NBB.Domain;
using NBB.Domain.Abstractions;
using NBB.EventStore.Abstractions;
using NBB.Messaging.Host;
using NBB.Payments.Data;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

builder.Services
    .AddMediator(options => options.ServiceLifetime = ServiceLifetime.Scoped)
    .AddMediatorIntegration();

// Serialization:UseSystemTextJson switches messages, events and process stream ids from the backward compatible
// Newtonsoft.Json serializers to System.Text.Json
var useSystemTextJson = builder.Configuration.GetValue<bool>("Serialization:UseSystemTextJson");
builder.Services
    .AddMessageBus(o => { if (useSystemTextJson) o.UseSystemTextSerializer(); })
    .AddJetStreamTransport(builder.Configuration);
builder.Services.AddPaymentsWriteDataAccess();
builder.Services.AddEventStore(es =>
{
    if (useSystemTextJson)
        es.UseSystemTextJson(o => o.Converters.Add(new SystemTextJsonSingleValueObjectConverter()));
    else
        es.UseNewtownsoftJson(new SingleValueObjectConverter());
    es.UseAdoNetEventRepository(opts => opts.FromConfiguration());
});

builder.Services.AddMessagingHost(
    builder.Configuration,
    hostBuilder => hostBuilder
    .Configure(configBuilder => configBuilder
        .AddSubscriberServices(subscriberBuilder => subscriberBuilder
            .FromMediatorHandledCommands().AddAllClasses()
            .FromMediatorHandledEvents().AddAllClasses()
        )
        .WithDefaultOptions()
        .UsePipeline(pipelineBuilder => pipelineBuilder
            .UseCorrelationMiddleware()
            .UseExceptionHandlingMiddleware()
            .UseDefaultResiliencyMiddleware()
            .UseMediatorMiddleware()
        )
    )
);

builder.Services
    .Decorate(typeof(IUow<>), typeof(DomainUowDecorator<>))
    .Decorate(typeof(IUow<>), typeof(EventPublishingUowDecorator<>))
    .Decorate(typeof(IUow<>), typeof(EventStoreUowDecorator<>));

var host = builder.Build();

await host.RunAsync();
