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
        /// Serializes messages with System.Text.Json (<see cref="SystemTextJsonMessageSerDes"/>), which reads property names
        /// case-insensitively and numbers written as strings, like Newtonsoft.Json.
        /// Unless this is called, messages are serialized with Newtonsoft.Json (<see cref="NewtonsoftJsonMessageSerDes"/>),
        /// as in older NBB versions. Call it only once every service exchanging these messages can read its output.
        /// </summary>
        public void UseSystemTextSerializer() => UsesSystemTextSerializer = true;

        internal bool UsesSystemTextSerializer { get; private set; }
    }
}
