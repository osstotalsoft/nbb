// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace NBB.Messaging.Abstractions.Tests
{
    public class DefaultDeadLetterQueueTests
    {
        private const string Topic = "some.topic";

        private readonly NewtonsoftJsonMessageSerDes _messageSerDes = new(Mock.Of<IMessageTypeRegistry>());
        private readonly CapturingPublisher _publisher = new();
        private readonly DefaultDeadLetterQueue _sut;

        public DefaultDeadLetterQueueTests()
        {
            _sut = new DefaultDeadLetterQueue(_publisher, _messageSerDes, NullLogger<DefaultDeadLetterQueue>.Instance);
        }

        [Fact]
        public async Task Should_publish_received_envelope_bytes_to_the_error_topic()
        {
            var envelopeBytes = _messageSerDes.SerializeMessageEnvelope(
                new MessagingEnvelope(new Dictionary<string, string>(), new { Value = 1 }));

            _sut.Push(new TransportReceivedData.EnvelopeBytes(envelopeBytes), Topic, new Exception("handler failed"));

            await ShouldPublishToErrorTopic();
        }

        [Fact]
        public async Task Should_publish_received_payload_bytes_and_headers_to_the_error_topic()
        {
            var payloadBytes = Encoding.UTF8.GetBytes("{\"Value\":1}");

            _sut.Push(new TransportReceivedData.PayloadBytesAndHeaders(payloadBytes, new Dictionary<string, string>()),
                Topic, new Exception("handler failed"));

            await ShouldPublishToErrorTopic();
        }

        [Fact]
        public async Task Should_publish_a_payload_system_text_json_can_serialize()
        {
            var envelope = new MessagingEnvelope(new Dictionary<string, string>(), new { Value = 1 });

            _sut.Push(envelope, Topic, new InvalidOperationException("handler failed"));

            var (message, _) = await _publisher.Published.WaitAsync(TimeSpan.FromSeconds(5),
                TestContext.Current.CancellationToken);
            var serDes = new SystemTextJsonMessageSerDes(Mock.Of<IMessageTypeRegistry>(x => x.GetTypeId(It.IsAny<Type>()) == "DeadLetter"));
            var json = Encoding.UTF8.GetString(serDes.SerializeMessageEnvelope(new MessagingEnvelope(new Dictionary<string, string>(), message)));

            // The same value Newtonsoft.Json writes for a System.Type
            json.Should().Contain(JsonSerializer.Serialize(typeof(InvalidOperationException).AssemblyQualifiedName));
        }

        private async Task ShouldPublishToErrorTopic()
        {
            // The dead letter queue publishes in the background
            var (message, options) = await _publisher.Published.WaitAsync(TimeSpan.FromSeconds(5),
                TestContext.Current.CancellationToken);

            options.TopicName.Should().Be(DefaultDeadLetterQueue.ErrorTopicName);
            message.Should().BeEquivalentTo(new { OriginalTopic = Topic, ErrorMessage = "handler failed" },
                o => o.ExcludingMissingMembers());
        }

        private sealed class CapturingPublisher : IMessageBusPublisher
        {
            private readonly TaskCompletionSource<(object Message, MessagingPublisherOptions Options)> _published =
                new(TaskCreationOptions.RunContinuationsAsynchronously);

            public Task<(object Message, MessagingPublisherOptions Options)> Published => _published.Task;

            public Task PublishAsync<T>(T message, MessagingPublisherOptions publisherOptions = null,
                CancellationToken cancellationToken = default)
            {
                _published.TrySetResult((message, publisherOptions));
                return Task.CompletedTask;
            }
        }
    }
}
