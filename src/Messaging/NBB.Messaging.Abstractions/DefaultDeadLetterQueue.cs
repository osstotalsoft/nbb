// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace NBB.Messaging.Abstractions
{
    public class DefaultDeadLetterQueue : IDeadLetterQueue
    {
        public const string ErrorTopicName = "_error";
        private const string PushErrorMessage = "Error publishing to dead letter queue";

        private readonly IMessageBusPublisher _messageBusPublisher;
        private readonly IMessageSerDes _messageSerDes;
        private readonly ILogger<DefaultDeadLetterQueue> _logger;

        public DefaultDeadLetterQueue(IMessageBusPublisher messageBusPublisher, IMessageSerDes messageSerDes, ILogger<DefaultDeadLetterQueue> logger)
        {
            _messageBusPublisher = messageBusPublisher;
            _messageSerDes = messageSerDes;
            _logger = logger;
        }

        public void Push(MessagingEnvelope messageEnvelope, string topicName, Exception ex)
        {
            try
            {
                var payload = new
                {
                    // The name Newtonsoft.Json wrote for the type; System.Text.Json does not serialize System.Type
                    ExceptionType = ex.GetType().AssemblyQualifiedName,
                    ErrorMessage = ex.Message,
                    ex.StackTrace,
                    ex.Source,
                    Data = messageEnvelope,
                    OriginalTopic = topicName,
                    OriginalSystem = messageEnvelope.Headers.TryGetValue(MessagingHeaders.Source, out var source) ? source : string.Empty,
                    CorrelationId = messageEnvelope.GetCorrelationId(),
                    MessageType = messageEnvelope.GetMessageTypeId(),
                    PublishTime = messageEnvelope.Headers.TryGetValue(MessagingHeaders.PublishTime, out var value) && DateTime.TryParse(value, out var publishTime)
                                  ? publishTime : default,
                    MessageId = messageEnvelope.Headers.TryGetValue(MessagingHeaders.MessageId, out var messageId) ? messageId : string.Empty
                };

                // Fire and forget
                Task.Run(async () => await Publish(payload));
            }
            catch (Exception localException)
            {
                // Pushing to DLQ should not throw exceptions
                _logger.LogError(localException, PushErrorMessage);
            }
        }

        public void Push(TransportReceivedData messageData, string topicName, Exception ex)
        {
            try
            {
                Action push = messageData switch
                {
                    TransportReceivedData.EnvelopeBytes(var envelopeBytes)
                        => () => Push(envelopeBytes, topicName, ex),
                    TransportReceivedData.PayloadBytesAndHeaders(var payloadBytes, var headers)
                        => () => Push(payloadBytes, headers, topicName, ex),
                };
                push();
            }
            catch (Exception localException)
            {
                // Pushing to DLQ should not throw exceptions
                _logger.LogError(localException, PushErrorMessage);
            }
        }

        private void Push(byte[] messageData, string topicName, Exception ex)
        {
            try
            {
                // Headers only deserialization; payload will be deserialized to ExpandoObject
                var partialEnvelope = _messageSerDes.DeserializeMessageEnvelope(messageData);
                Push(partialEnvelope, topicName, ex);
                return;
            }
            catch
            {
                // ignore partial deserialization exception
            }

            var envelopeString = Encoding.UTF8.GetString(messageData);
            var payload = new
            {
                ExceptionType = ex.GetType().AssemblyQualifiedName,
                Data = envelopeString,
                ErrorMessage = ex.Message,
                ex.StackTrace,
                ex.Source,
                OriginalTopic = topicName,
                OriginalSystem = string.Empty,
                PublishTime = DateTime.Now,
                MessageId = string.Empty
            };

            // Fire and forget
            Task.Run(async () => await Publish(payload));
        }

        private void Push(byte[] payloadData, IDictionary<string, string> headers, string topicName, Exception ex)
        {
            try
            {
                // Try untyped deserialization
                var untypedPayload = _messageSerDes.DeserializePayload<object>(payloadData, headers);
                Push(new MessagingEnvelope(headers, untypedPayload), topicName, ex);
                return;
            }
            catch
            {
                // ignore untyped deserialization exception
            }

            var payloadString = Encoding.UTF8.GetString(payloadData);

            Push(new MessagingEnvelope(headers, payloadString), topicName, ex);
        }

        private async Task Publish<T>(T payload)
        {
            try
            {
                await _messageBusPublisher.PublishAsync(payload, MessagingPublisherOptions.Default with { TopicName = ErrorTopicName }, default);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, PushErrorMessage);
            }
        }
    }
}
