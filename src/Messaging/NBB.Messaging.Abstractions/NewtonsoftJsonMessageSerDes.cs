// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Serializes messages with Newtonsoft.Json, the format older NBB versions use.
    /// It is the default, unless <see cref="MessageBusOptions.UseSystemTextSerializer"/> is called.
    /// </summary>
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
            var payload = Deserialize<JObject>(payloadBytes);
            var messageTypeId = MessageOutputTypeResolver.GetMessageTypeId(metadata);
            var outputType = ResolveOutputType<TMessage>(messageTypeId, options);

            return (TMessage)payload.ToObject(outputType);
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
            var partialEnvelope = Deserialize<MessagingEnvelope<JObject>>(envelopeData);
            var messageTypeId = partialEnvelope.GetMessageTypeId();
            var outputType = ResolveOutputType<TMessage>(messageTypeId, options);

            return new MessagingEnvelope<TMessage>(partialEnvelope.Headers,
                (TMessage)partialEnvelope.Payload.ToObject(outputType));
        }

        public byte[] SerializeMessageEnvelope(MessagingEnvelope envelope, MessageSerDesOptions options = null)
        {
            var messageTypeId = _messageTypeRegistry.GetTypeId(envelope.Payload.GetType());
            envelope.SetHeader(MessagingHeaders.MessageType, messageTypeId, true);

            return Serialize(envelope);
        }
        private Type ResolveOutputType<TMessage>(string messageTypeId, MessageSerDesOptions options) =>
            MessageOutputTypeResolver.Resolve<TMessage>(_messageTypeRegistry, messageTypeId, options);

        private T Deserialize<T>(byte[] data)
        {
            var envelopeString = System.Text.Encoding.UTF8.GetString(data);

            return JsonConvert.DeserializeObject<T>(envelopeString);
        }

        private byte[] Serialize<T>(T message)
        {
            var json = JsonConvert.SerializeObject(message, new JsonSerializerSettings()
            {
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore
            });

            return System.Text.Encoding.UTF8.GetBytes(json);
        }
    }
}
