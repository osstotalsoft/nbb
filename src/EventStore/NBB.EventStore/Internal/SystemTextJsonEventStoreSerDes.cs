// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Text.Json;

namespace NBB.EventStore.Internal
{
    /// <summary>
    /// Serializes events and snapshots with System.Text.Json, using the options it is given and nothing else.
    /// It does not read everything <see cref="NewtonsoftJsonEventStoreSerDes"/> wrote, so use it
    /// (<c>UseSystemTextJson</c> on the event store builder) only for a store whose stored events
    /// and snapshots it has been verified to read.
    /// </summary>
    public class SystemTextJsonEventStoreSerDes : IEventStoreSerDes
    {
        private readonly JsonSerializerOptions _jsonSerializerOptions;

        public SystemTextJsonEventStoreSerDes(JsonSerializerOptions jsonSerializerOptions = null)
        {
            _jsonSerializerOptions = jsonSerializerOptions ?? JsonSerializerOptions.Default;
        }

        // The runtime type: the event store passes events as object.
        public string Serialize(object obj) =>
            JsonSerializer.Serialize(obj, obj.GetType(), _jsonSerializerOptions);

        public object Deserialize(string strObj, Type type) =>
            JsonSerializer.Deserialize(strObj, type, _jsonSerializerOptions);
    }
}
