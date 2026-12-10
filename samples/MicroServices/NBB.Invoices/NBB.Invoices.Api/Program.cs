// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NBB.Correlation.AspNet;
using NBB.Invoices.Data;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllers();
// Serialization:UseSystemTextJson switches messages, events and process stream ids from the backward compatible
// Newtonsoft.Json serializers to System.Text.Json
var useSystemTextJson = builder.Configuration.GetValue<bool>("Serialization:UseSystemTextJson");
builder.Services
    .AddMessageBus(o => { if (useSystemTextJson) o.UseSystemTextSerializer(); })
    .AddJetStreamTransport(builder.Configuration);
builder.Services.AddInvoicesReadDataAccess();

var app = builder.Build();

app.UseCorrelation();

app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
