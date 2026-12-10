// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NBB.Messaging.Host;
using System.Linq;
using System.Reflection;

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults();

// generated types are internal because NBB.Mono references this host and generates its own Mediator
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.GenerateTypesAsInternal = true;
});

// Serialization:UseSystemTextJson switches messages, events and process stream ids from the backward compatible
// Newtonsoft.Json serializers to System.Text.Json
var useSystemTextJson = builder.Configuration.GetValue<bool>("Serialization:UseSystemTextJson");
builder.Services
    .AddMessageBus(o => { if (useSystemTextJson) o.UseSystemTextSerializer(); })
    .AddJetStreamTransport(builder.Configuration);

builder.Services.AddEventStore(es =>
{
    if (useSystemTextJson)
        es.UseSystemTextJson();
    else
        es.UseNewtownsoftJson();
    es.UseAdoNetEventRepository(o => o.FromConfiguration());
});

var integrationMessageAssemblies = new[] {
    typeof(NBB.Contracts.PublishedLanguage.ContractValidated).Assembly,
    typeof(NBB.Invoices.PublishedLanguage.InvoiceCreated).Assembly,
    typeof(NBB.Payments.PublishedLanguage.PayableCreated).Assembly,
};

builder.Services.AddMessagingHost(
    builder.Configuration,
    hostBuilder => hostBuilder
    .Configure(configBuilder => configBuilder
        .AddSubscriberServices(subscriberBuilder => subscriberBuilder
            .FromMediatorHandledEvents().AddClassesWhere(t => integrationMessageAssemblies.Contains(t.Assembly))
        )
        .WithDefaultOptions()
        .UsePipeline(pipelineBuilder => pipelineBuilder
            .UseCorrelationMiddleware()
            .UseExceptionHandlingMiddleware()
            .UseDefaultResiliencyMiddleware()
            .UseMediatorMiddleware()
        )
    ));

builder.Services
    .AddProcessManager(o => { if (useSystemTextJson) o.UseSystemTextInstanceIdentitySerializer(); }, Assembly.GetEntryAssembly())
    .AddProcessManagerMediatorHandlers();

var host = builder.Build();

await host.RunAsync();
