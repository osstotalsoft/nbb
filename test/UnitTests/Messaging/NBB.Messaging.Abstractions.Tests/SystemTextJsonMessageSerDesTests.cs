// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Dynamic;
using System.Globalization;
using System.Linq;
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

        private const string UntypedPayload = """
            {
              "Text": "something", "Integer": 5, "Negative": -3, "Decimal": 117.5, "WholeDouble": 1.0, "Exponent": 1e3,
              "Big": 123456789012345678901234, "True": true, "False": false, "Null": null,
              "Date": "2024-01-01T10:00:00", "UtcDate": "2024-01-01T10:00:00Z", "OffsetDate": "2024-01-01T10:00:00+02:00",
              "DateOnly": "2024-01-01", "NotADate": "2024-01-01Tsomething",
              "Nested": { "Price": 23.5, "Empty": {} }, "List": [1, "a", [2, { "Inner": 3 }], null], "EmptyList": []
            }
            """;

        /// <summary>
        /// The value types and values of an untyped payload, nested ones included, to compare the serializers.
        /// </summary>
        private static string Describe(object value) =>
            value switch
            {
                null => "null",
                IDictionary<string, object> properties =>
                    $"{value.GetType().Name} {{ {string.Join(", ", properties.Select(p => $"{p.Key}: {Describe(p.Value)}"))} }}",
                List<object> items => $"List [ {string.Join(", ", items.Select(Describe))} ]",
                DateTime dateTime => $"DateTime({dateTime.Kind}) {dateTime:O}",
                IFormattable formattable => $"{value.GetType().Name} {formattable.ToString(null, CultureInfo.InvariantCulture)}",
                _ => $"{value.GetType().Name} {value}"
            };

        [Fact]
        public void Should_deserialize_an_untyped_payload_with_the_value_types_newtonsoft_json_gives()
        {
            var bytes = Encoding.UTF8.GetBytes(UntypedPayload);

            var expected = new NewtonsoftJsonMessageSerDes(Registry()).DeserializePayload<object>(bytes);
            var actual = new SystemTextJsonMessageSerDes(Registry()).DeserializePayload<object>(bytes);

            Describe(actual).Should().Be(Describe(expected));
        }

        [Fact]
        public void Should_deserialize_an_untyped_envelope_payload_with_the_value_types_newtonsoft_json_gives()
        {
            var bytes = Encoding.UTF8.GetBytes($$"""{"Headers": {}, "Payload": {{UntypedPayload}} }""");

            var expected = new NewtonsoftJsonMessageSerDes(Registry()).DeserializeMessageEnvelope<object>(bytes);
            var actual = new SystemTextJsonMessageSerDes(Registry()).DeserializeMessageEnvelope<object>(bytes);

            Describe(actual.Payload).Should().Be(Describe(expected.Payload));
        }

        [Fact]
        public void Should_read_an_untyped_payload_as_dynamic()
        {
            var sut = new SystemTextJsonMessageSerDes(Registry());

            dynamic payload = sut.DeserializePayload<object>(Encoding.UTF8.GetBytes(UntypedPayload));

            decimal amount = (decimal)payload.Decimal * payload.Integer;
            amount.Should().Be(587.5m);
            ((double)payload.Nested.Price).Should().Be(23.5);
            ((string)payload.Text).Should().Be("something");
        }

        [Fact]
        public void Should_round_trip_an_untyped_payload()
        {
            var sut = new SystemTextJsonMessageSerDes(Registry());
            var original = sut.DeserializePayload<object>(Encoding.UTF8.GetBytes(UntypedPayload));

            var (payloadBytes, _) = sut.SerializePayload(original);
            var deserialized = sut.DeserializePayload<object>(payloadBytes);

            Describe(deserialized).Should().Be(Describe(original));
        }

        [Fact]
        public void Should_write_an_untyped_payload_newtonsoft_json_reads_with_the_same_value_types()
        {
            var bytes = Encoding.UTF8.GetBytes(UntypedPayload);
            var expected = new NewtonsoftJsonMessageSerDes(Registry()).DeserializePayload<object>(bytes);
            var sut = new SystemTextJsonMessageSerDes(Registry());

            var (payloadBytes, _) = sut.SerializePayload(sut.DeserializePayload<object>(bytes));
            var actual = new NewtonsoftJsonMessageSerDes(Registry()).DeserializePayload<object>(payloadBytes);

            Describe(actual).Should().Be(Describe(expected));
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
        public void Should_read_an_envelope_with_camel_case_names()
        {
            // As @totalsoft/message-bus (Node.js) writes it
            var bytes = Encoding.UTF8.GetBytes("""
                {"payload": {"contractId": 11232, "partnerId": 1122312, "details": "something"}, "headers": {"nbb-source": "portal"}}
                """);

            var deserialized = new SystemTextJsonMessageSerDes(Registry()).DeserializeMessageEnvelope<TestMessage>(bytes);

            deserialized.Payload.Should().Be(new TestMessage(11232, 1122312, "something"));
            deserialized.Headers.Should().ContainKey(MessagingHeaders.Source).WhoseValue.Should().Be("portal");
        }

        [Fact]
        public void Should_read_a_payload_with_camel_case_names()
        {
            var bytes = Encoding.UTF8.GetBytes("""{"contractId": 11232, "partnerId": 1122312, "details": "something"}""");

            var deserialized = new SystemTextJsonMessageSerDes(Registry()).DeserializePayload<TestMessage>(bytes);

            deserialized.Should().Be(new TestMessage(11232, 1122312, "something"));
        }

        [Fact]
        public void Should_read_numbers_written_as_strings()
        {
            var bytes = Encoding.UTF8.GetBytes("""
                {"Headers": {}, "Payload": {"ContractId": "11232", "PartnerId": "1122312", "Details": "something"}}
                """);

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
