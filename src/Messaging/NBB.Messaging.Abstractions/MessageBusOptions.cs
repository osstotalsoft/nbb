// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Options of the message bus, set when calling AddMessageBus.
    /// </summary>
    public class MessageBusOptions
    {
        /// <summary>
        /// Backward compatibility flag, true by default: messages are serialized with Newtonsoft.Json
        /// (<see cref="NewtonsoftJsonMessageSerDes"/>), as in older NBB versions.
        /// Set it to false to use System.Text.Json (<see cref="SystemTextJsonMessageSerDes"/>) with its default options,
        /// once every service exchanging these messages can read its output.
        /// </summary>
        public bool UseBackwardCompatibleSerializer { get; set; } = true;
    }
}
