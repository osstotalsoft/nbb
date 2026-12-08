// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

// External infrastructure: the SQL Server connection string comes from user secrets, the NATS JetStream server from appsettings
var sql = builder.AddConnectionString("sql");
var jetstream = builder.AddConnectionString("jetstream");

var contractsDb = sql.AddDatabase("contracts-db", "NBB_Contracts");
var invoicesDb = sql.AddDatabase("invoices-db", "NBB_Invoices");
var paymentsDb = sql.AddDatabase("payments-db", "NBB_Payments");

// Contracts
var contractsMigrations = builder.AddDotnetProject("contracts-migrations", "../NBB.Contracts/NBB.Contracts.Migrations/NBB.Contracts.Migrations.csproj")
    .WithReference(contractsDb, connectionName: "DefaultConnection")
    .WithEnvironment("EventStore__NBB__ConnectionString", contractsDb);

builder.AddDotnetProject("contracts-api", "../NBB.Contracts/NBB.Contracts.Api/NBB.Contracts.Api.csproj")
    .WithReference(contractsDb, connectionName: "DefaultConnection")
    .WithJetStream(jetstream)
    .WithSerialization()
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(contractsMigrations);

builder.AddDotnetProject("contracts-worker", "../NBB.Contracts/NBB.Contracts.Worker/NBB.Contracts.Worker.csproj")
    .WithReference(contractsDb, connectionName: "DefaultConnection")
    .WithEnvironment("EventStore__NBB__ConnectionString", contractsDb)
    .WithJetStream(jetstream)
    .WithSerialization()
    .WaitForCompletion(contractsMigrations);

// Invoices
var invoicesMigrations = builder.AddDotnetProject("invoices-migrations", "../NBB.Invoices/NBB.Invoices.Migrations/NBB.Invoices.Migrations.csproj")
    .WithReference(invoicesDb, connectionName: "DefaultConnection")
    .WithEnvironment("EventStore__NBB__ConnectionString", invoicesDb);

// Invoices:UseFSharp switches to the F# implementation (NBB.Invoices.FSharp), a drop-in replacement
// that serves the same API and handles the same published language messages
var useFSharpInvoices = builder.Configuration.GetValue<bool>("Invoices:UseFSharp");

var invoicesApi = useFSharpInvoices
    ? builder.AddDotnetProject("invoices-api", "../NBB.Invoices.FSharp/NBB.Invoices.FSharp.Api/NBB.Invoices.FSharp.Api.fsproj")
    : builder.AddDotnetProject("invoices-api", "../NBB.Invoices/NBB.Invoices.Api/NBB.Invoices.Api.csproj");

invoicesApi
    .WithReference(invoicesDb, connectionName: "DefaultConnection")
    .WithJetStream(jetstream)
    .WithSerialization()
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(invoicesMigrations);

var invoicesWorker = useFSharpInvoices
    ? builder.AddDotnetProject("invoices-worker", "../NBB.Invoices.FSharp/NBB.Invoices.FSharp.Worker/NBB.Invoices.FSharp.Worker.fsproj")
    : builder.AddDotnetProject("invoices-worker", "../NBB.Invoices/NBB.Invoices.Worker/NBB.Invoices.Worker.csproj");

invoicesWorker
    .WithReference(invoicesDb, connectionName: "DefaultConnection")
    .WithEnvironment("EventStore__NBB__ConnectionString", invoicesDb)
    .WithJetStream(jetstream)
    .WithSerialization()
    .WaitForCompletion(invoicesMigrations);

// Payments
var paymentsMigrations = builder.AddDotnetProject("payments-migrations", "../NBB.Payments/NBB.Payments.Migrations/NBB.Payments.Migrations.csproj")
    .WithReference(paymentsDb, connectionName: "DefaultConnection")
    .WithEnvironment("EventStore__NBB__ConnectionString", paymentsDb);

builder.AddDotnetProject("payments-api", "../NBB.Payments/NBB.Payments.Api/NBB.Payments.Api.csproj")
    .WithReference(paymentsDb, connectionName: "DefaultConnection")
    .WithJetStream(jetstream)
    .WithSerialization()
    .WithHttpHealthCheck("/health")
    .WaitForCompletion(paymentsMigrations);

builder.AddDotnetProject("payments-worker", "../NBB.Payments/NBB.Payments.Worker/NBB.Payments.Worker.csproj")
    .WithReference(paymentsDb, connectionName: "DefaultConnection")
    .WithEnvironment("EventStore__NBB__ConnectionString", paymentsDb)
    .WithJetStream(jetstream)
    .WithSerialization()
    .WaitForCompletion(paymentsMigrations);

// Orchestration: the process manager keeps its event store in the Invoices database
builder.AddDotnetProject("orchestration", "../NBB.MicroServicesOrchestration/NBB.MicroServicesOrchestration.csproj")
    .WithEnvironment("EventStore__NBB__ConnectionString", invoicesDb)
    .WithJetStream(jetstream)
    .WithSerialization()
    .WaitForCompletion(invoicesMigrations);

builder.Build().Run();
