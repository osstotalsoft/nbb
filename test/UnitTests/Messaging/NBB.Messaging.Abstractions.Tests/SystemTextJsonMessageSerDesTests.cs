// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Reflection;
using System.Text;
using FluentAssertions;
using Moq;
using Xunit;

namespace NBB.Messaging.Abstractions.Tests
{
    public class SystemTextJsonMessageSerDesTests
    {
        public interface ITestInterface
        {
        }

        public record TestMessage(long ContractId, long PartnerId, string Details) : ITestInterface;

        private static IMessageTypeRegistry Registry() =>
            Mock.Of<IMessageTypeRegistry>(x =>
                x.ResolveType(It.IsAny<string>(), It.IsAny<IEnumerable<Assembly>>()) == typeof(TestMessage) &&
                x.GetTypeId(It.IsAny<Type>()) == "TestMessage");

        private static MessageSerDesOptions DynamicDeserialization => new()
        {
            UseDynamicDeserialization = true,
            DynamicDeserializationScannedAssemblies = new[] { Assembly.GetExecutingAssembly() }
        };

        [Fact]
        public void Should_round_trip_a_message_envelope()
        {
            var sut = new SystemTextJsonMessageSerDes(Registry());
            var message = new TestMessage(11232, 1122312, "something");

            var bytes = sut.SerializeMessageEnvelope(new MessagingEnvelope(new Dictionary<string, string>(), message));
            var deserialized = sut.DeserializeMessageEnvelope<TestMessage>(bytes);

            deserialized.Payload.Should().Be(message);
            deserialized.Headers.Should().ContainKey(MessagingHeaders.MessageType).WhoseValue.Should().Be("TestMessage");
        }

        [Fact]
        public void Should_round_trip_a_payload()
        {
            var sut = new SystemTextJsonMessageSerDes(Registry());
            var message = new TestMessage(11232, 1122312, "something");

            var (payloadBytes, metadata) = sut.SerializePayload(message);
            var deserialized = sut.DeserializePayload<TestMessage>(payloadBytes, metadata);

            deserialized.Should().Be(message);
        }

        [Fact]
        public void Should_serialize_a_payload_by_its_runtime_type()
        {
            var sut = new SystemTextJsonMessageSerDes(Registry());
            ITestInterface message = new TestMessage(11232, 1122312, "something");

            var (payloadBytes, _) = sut.SerializePayload(message);

            Encoding.UTF8.GetString(payloadBytes).Should().Contain("\"Details\":\"something\"");
        }

        [Fact]
        public void Should_deserialize_into_the_type_named_in_the_headers()
        {
            var sut = (IMessageSerDes)new SystemTextJsonMessageSerDes(Registry());
            var bytes = sut.SerializeMessageEnvelope(new MessagingEnvelope(new Dictionary<string, string>(),
                new TestMessage(11232, 1122312, "something")));

            var deserialized = sut.DeserializeMessageEnvelope<ITestInterface>(bytes, DynamicDeserialization);

            deserialized.Payload.Should().BeOfType<TestMessage>();
        }

        [Fact]
        public void Should_deserialize_an_untyped_payload_into_an_expando_object()
        {
            var sut = (IMessageSerDes)new SystemTextJsonMessageSerDes(Registry());
            var bytes = sut.SerializeMessageEnvelope(new MessagingEnvelope(new Dictionary<string, string>(),
                new TestMessage(11232, 1122312, "something")));

            var deserialized = sut.DeserializeMessageEnvelope(bytes);

            deserialized.Payload.Should().BeOfType<ExpandoObject>()
                .Which.Should().ContainKey("Details");
        }

        [Fact]
        public void Should_read_an_envelope_written_by_newtonsoft_json()
        {
            var bytes = new NewtonsoftJsonMessageSerDes(Registry()).SerializeMessageEnvelope(
                new MessagingEnvelope(new Dictionary<string, string>(), new TestMessage(11232, 1122312, "something")));

            var deserialized = new SystemTextJsonMessageSerDes(Registry()).DeserializeMessageEnvelope<TestMessage>(bytes);

            deserialized.Payload.Should().Be(new TestMessage(11232, 1122312, "something"));
        }

        [Fact]
        public void Should_write_an_envelope_newtonsoft_json_reads()
        {
            var bytes = new SystemTextJsonMessageSerDes(Registry()).SerializeMessageEnvelope(
                new MessagingEnvelope(new Dictionary<string, string>(), new TestMessage(11232, 1122312, "something")));

            var deserialized = new NewtonsoftJsonMessageSerDes(Registry()).DeserializeMessageEnvelope<TestMessage>(bytes);

            deserialized.Payload.Should().Be(new TestMessage(11232, 1122312, "something"));
        }
    }
}
