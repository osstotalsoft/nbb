// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Configuration;

internal static class SerializationExtensions
{
    /// <summary>
    /// Tells a service whether to serialize messages, events and process stream ids with System.Text.Json instead of
    /// the backward compatible Newtonsoft.Json serializers: <c>Serialization:Services:{resource name}:UseSystemTextJson</c>
    /// when set, otherwise <c>Serialization:UseSystemTextJson</c> (false by default).
    /// Setting it for some services only runs a mixed platform, like one where not all services are upgraded.
    /// </summary>
    internal static IResourceBuilder<T> WithSerialization<T>(this IResourceBuilder<T> resource)
        where T : IResourceWithEnvironment
    {
        var configuration = resource.ApplicationBuilder.Configuration;
        var useSystemTextJson =
            configuration.GetValue<bool?>($"Serialization:Services:{resource.Resource.Name}:UseSystemTextJson")
            ?? configuration.GetValue<bool>("Serialization:UseSystemTextJson");

        return resource.WithEnvironment("Serialization__UseSystemTextJson", useSystemTextJson ? "true" : "false");
    }
}
