// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Dynamic;

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Chooses the type a received payload is deserialized into, for every <see cref="IMessageSerDes"/> implementation.
    /// </summary>
    internal static class MessageOutputTypeResolver
    {
        public static string GetMessageTypeId(IDictionary<string, string> metadata) =>
            metadata == null ? null : new MessagingEnvelope(metadata, new object()).GetMessageTypeId();

        public static Type Resolve<TMessage>(IMessageTypeRegistry messageTypeRegistry, string messageTypeId,
            MessageSerDesOptions options)
        {
            var runtimeType = ResolveRuntimeType(messageTypeRegistry, messageTypeId, typeof(TMessage), options);

            return runtimeType ?? (typeof(TMessage) == typeof(object) ? typeof(ExpandoObject) : typeof(TMessage));
        }

        private static Type ResolveRuntimeType(IMessageTypeRegistry messageTypeRegistry, string messageTypeId,
            Type expectedType, MessageSerDesOptions options)
        {
            if (!options.UseDynamicDeserialization)
                return null;

            if (messageTypeId == null)
            {
                if (expectedType == null || expectedType.IsAbstract || expectedType.IsInterface)
                    throw new Exception("Type information was not found in MessageType header");

                return null;
            }

            var runtimeType =
                messageTypeRegistry.ResolveType(messageTypeId, options.DynamicDeserializationScannedAssemblies);

            if (runtimeType == null)
                return null;

            if (expectedType != null && !expectedType.IsAssignableFrom(runtimeType))
                throw new Exception($"Incompatible types: expected {expectedType} and found {runtimeType}");

            return runtimeType;
        }
    }
}
