// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using NBB.EventStore;
using NBB.EventStore.Abstractions;
using NBB.EventStore.Internal;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text.Json;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddEventStore(this IServiceCollection services, Action<EventStoreOptionsBuilder> optionsAction)
    {
        services.AddScoped<IEventStore, EventStore>();
        services.AddScoped<ISnapshotStore, SnapshotStore>();

        var b = new EventStoreOptionsBuilder();
        optionsAction?.Invoke(b);
        ((IEventStoreOptionsBuilder)b).AddServices(services);

        return services;
    }
}


public interface IEventStoreOptionsBuilder
{
    EventStoreOptionsBuilder AdExtension(Action<IServiceCollection> extension);
    void AddServices(IServiceCollection services);
}

public class EventStoreOptionsBuilder: IEventStoreOptionsBuilder
{
    private readonly List<Action<IServiceCollection>> extensions = new();

    EventStoreOptionsBuilder IEventStoreOptionsBuilder.AdExtension(Action<IServiceCollection> extension)
    {
        extensions.Add(extension);
        return this;
    }

    void IEventStoreOptionsBuilder.AddServices(IServiceCollection services) =>
        extensions.ForEach(e => e(services));

    /// <summary>
    /// Serializes events and snapshots with Newtonsoft.Json, as older NBB versions do.
    /// </summary>
    public EventStoreOptionsBuilder UseNewtownsoftJson(params JsonConverter[] converters)
        => ((IEventStoreOptionsBuilder)this).AdExtension(services => services.AddSingleton<IEventStoreSerDes>(sp => new NewtonsoftJsonEventStoreSerDes(converters)));

    /// <summary>
    /// Serializes events and snapshots with System.Text.Json, with its default options changed by <paramref name="configure"/>.
    /// Stored events and snapshots keep the format they were written in: switch a store written with
    /// <see cref="UseNewtownsoftJson"/> only once System.Text.Json has been verified to read them.
    /// </summary>
    public EventStoreOptionsBuilder UseSystemTextJson(Action<JsonSerializerOptions> configure = null)
    {
        var options = new JsonSerializerOptions();
        configure?.Invoke(options);

        return ((IEventStoreOptionsBuilder)this).AdExtension(services => services.AddSingleton<IEventStoreSerDes>(new SystemTextJsonEventStoreSerDes(options)));
    }
}
