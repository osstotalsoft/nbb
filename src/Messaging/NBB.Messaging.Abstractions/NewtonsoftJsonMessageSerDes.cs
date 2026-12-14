// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Serializes messages with Newtonsoft.Json, the format older NBB versions use.
    /// It is the default, unless <see cref="MessageBusOptions.UseSystemTextSerializer"/> is called.
    /// </summary>
    /// <remarks>
    /// The payload is read straight into its output type, not through a <c>JObject</c>: a <c>JObject</c> holds
    /// numbers as <see cref="double"/>s, so <see cref="decimal"/> properties would lose precision (on .NET 11 even
    /// 1234.56 would arrive as 1234.5599999999999454303178936).
    /// </remarks>
    public class NewtonsoftJsonMessageSerDes : IMessageSerDes
    {
        private readonly IMessageTypeRegistry _messageTypeRegistry;

        public NewtonsoftJsonMessageSerDes(IMessageTypeRegistry messageTypeRegistry)
        {
            _messageTypeRegistry = messageTypeRegistry;
        }

        public TMessage DeserializePayload<TMessage>(byte[] payloadBytes, IDictionary<string, string> metadata = null,
            MessageSerDesOptions options = null)
        {
            options ??= MessageSerDesOptions.Default;
            var messageTypeId = MessageOutputTypeResolver.GetMessageTypeId(metadata);
            var outputType = ResolveOutputType<TMessage>(messageTypeId, options);

            return (TMessage)Deserialize(payloadBytes, outputType);
        }

        public (byte[] payloadBytes, IDictionary<string, string> additionalMetadata)
            SerializePayload<TMessage>(TMessage message, MessageSerDesOptions options = null)
        {
            var messageTypeId = _messageTypeRegistry.GetTypeId(message.GetType());
            var additionalMetadata = new Dictionary<string, string> { { MessagingHeaders.MessageType, messageTypeId } };

            return (Serialize(message), additionalMetadata);
        }

        public MessagingEnvelope<TMessage> DeserializeMessageEnvelope<TMessage>(byte[] envelopeData,
            MessageSerDesOptions options = null)
        {
            options ??= MessageSerDesOptions.Default;
            // The headers say what type the payload is, so they are read first and the envelope again with that type.
            var headers = ((EnvelopeHeaders)Deserialize(envelopeData, typeof(EnvelopeHeaders))).Headers;
            var messageTypeId = MessageOutputTypeResolver.GetMessageTypeId(headers);
            var outputType = ResolveOutputType<TMessage>(messageTypeId, options);
            var envelope = (MessagingEnvelope)Deserialize(envelopeData,
                typeof(MessagingEnvelope<>).MakeGenericType(outputType));

            return new MessagingEnvelope<TMessage>(envelope.Headers, (TMessage)envelope.Payload);
        }

        public byte[] SerializeMessageEnvelope(MessagingEnvelope envelope, MessageSerDesOptions options = null)
        {
            var messageTypeId = _messageTypeRegistry.GetTypeId(envelope.Payload.GetType());
            envelope.SetHeader(MessagingHeaders.MessageType, messageTypeId, true);

            return Serialize(envelope);
        }
        private Type ResolveOutputType<TMessage>(string messageTypeId, MessageSerDesOptions options) =>
            MessageOutputTypeResolver.Resolve<TMessage>(_messageTypeRegistry, messageTypeId, options);

        private static object Deserialize(byte[] data, Type type) =>
            JsonConvert.DeserializeObject(Encoding.UTF8.GetString(data), type);

        private byte[] Serialize<T>(T message)
        {
            var json = JsonConvert.SerializeObject(message, new JsonSerializerSettings()
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            });

            return Encoding.UTF8.GetBytes(json);
        }

        /// <summary>
        /// The envelope without its payload, which is skipped.
        /// </summary>
        private sealed class EnvelopeHeaders
        {
            public Dictionary<string, string> Headers { get; set; }
        }
    }
}
