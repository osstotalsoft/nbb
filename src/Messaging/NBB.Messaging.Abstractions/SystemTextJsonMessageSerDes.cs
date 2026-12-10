// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Serializes messages with System.Text.Json. It writes property names as declared (PascalCase for .NET contracts)
    /// and, like Newtonsoft.Json, reads them case-insensitively and reads numbers written as strings, so it accepts
    /// camelCase messages, such as the envelopes @totalsoft/message-bus (Node.js) writes. A converter reads untyped
    /// payloads like Newtonsoft.Json does.
    /// Its output is not guaranteed to match what <see cref="NewtonsoftJsonMessageSerDes"/> writes or reads,
    /// so turn it on (<see cref="MessageBusOptions.UseSystemTextSerializer"/>) only when every service
    /// exchanging these messages can read it.
    /// </summary>
    /// <remarks>
    /// A payload received as <see cref="object"/> without a resolved type is deserialized into an
    /// <see cref="ExpandoObject"/> with the value types <see cref="NewtonsoftJsonMessageSerDes"/> gives it: nested
    /// <see cref="ExpandoObject"/>s, lists, <see cref="long"/>s, <see cref="double"/>s, strings and date-times.
    /// </remarks>
    public class SystemTextJsonMessageSerDes : IMessageSerDes
    {
        private readonly IMessageTypeRegistry _messageTypeRegistry;
        // Read like Newtonsoft.Json: other publishers write camelCase or string-encoded numbers, which a case-sensitive,
        // strict reader would leave unset or reject.
        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            Converters = { new SystemTextJsonExpandoObjectConverter() }
        };


        public SystemTextJsonMessageSerDes(IMessageTypeRegistry messageTypeRegistry)
        {
            _messageTypeRegistry = messageTypeRegistry;
        }

        public TMessage DeserializePayload<TMessage>(byte[] payloadBytes, IDictionary<string, string> metadata = null,
            MessageSerDesOptions options = null)
        {
            options ??= MessageSerDesOptions.Default;
            var messageTypeId = MessageOutputTypeResolver.GetMessageTypeId(metadata);
            var outputType = MessageOutputTypeResolver.Resolve<TMessage>(_messageTypeRegistry, messageTypeId, options);

            return (TMessage)JsonSerializer.Deserialize(payloadBytes, outputType, SerializerOptions);
        }

        public (byte[] payloadBytes, IDictionary<string, string> additionalMetadata)
            SerializePayload<TMessage>(TMessage message, MessageSerDesOptions options = null)
        {
            var messageType = message.GetType();
            var messageTypeId = _messageTypeRegistry.GetTypeId(messageType);
            var additionalMetadata = new Dictionary<string, string> { { MessagingHeaders.MessageType, messageTypeId } };

            // The runtime type, not TMessage: an interface or base class would drop the other properties.
            return (JsonSerializer.SerializeToUtf8Bytes(message, messageType, SerializerOptions), additionalMetadata);
        }

        public MessagingEnvelope<TMessage> DeserializeMessageEnvelope<TMessage>(byte[] envelopeData,
            MessageSerDesOptions options = null)
        {
            options ??= MessageSerDesOptions.Default;
            var partialEnvelope = JsonSerializer.Deserialize<PartialEnvelope>(envelopeData, SerializerOptions)
                ?? throw new JsonException("The message envelope is null");
            var headers = partialEnvelope.Headers
                ?? throw new JsonException("The message envelope has no headers");
            var messageTypeId = MessageOutputTypeResolver.GetMessageTypeId(headers);
            var outputType = MessageOutputTypeResolver.Resolve<TMessage>(_messageTypeRegistry, messageTypeId, options);

            return new MessagingEnvelope<TMessage>(headers,
                (TMessage)partialEnvelope.Payload.Deserialize(outputType, SerializerOptions));
        }

        public byte[] SerializeMessageEnvelope(MessagingEnvelope envelope, MessageSerDesOptions options = null)
        {
            var messageTypeId = _messageTypeRegistry.GetTypeId(envelope.Payload.GetType());
            envelope.SetHeader(MessagingHeaders.MessageType, messageTypeId, true);

            // As the base record, whose Payload is declared object, so the payload is written with its runtime type.
            return JsonSerializer.SerializeToUtf8Bytes(envelope, typeof(MessagingEnvelope), SerializerOptions);
        }

        /// <summary>
        /// The envelope with its payload left as JSON, until the headers say what type to read it into.
        /// </summary>
        private sealed record PartialEnvelope(Dictionary<string, string> Headers, JsonElement Payload);
    }
}
