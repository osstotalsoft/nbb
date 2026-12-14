// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using NBB.Messaging.Abstractions;

namespace MessagingBenchmarks
{
    public record OrderLine(string Sku, string Description, int Quantity, decimal UnitPrice);

    public record OrderCreated(
        Guid OrderId,
        string CustomerName,
        decimal Amount,
        DateTime CreatedAt,
        bool IsPriority,
        List<OrderLine> Lines);

    /// <summary>
    /// The serializer calls a message makes: the publisher serializes the envelope (NATS, JetStream) or the payload (Rusi),
    /// and the subscriber deserializes it into the message type it handles.
    /// </summary>
    [MemoryDiagnoser]
    public class MessageSerDesBenchmarks
    {
        private IMessageSerDes _serDes;
        private MessagingEnvelope _envelope;
        private OrderCreated _message;
        private byte[] _envelopeBytes;
        private byte[] _payloadBytes;
        private Dictionary<string, string> _payloadHeaders;

        [ParamsSource(nameof(Serializers))]
        public string Serializer { get; set; }

        /// <summary>Number of order lines in the message: a small and a large message.</summary>
        [Params(1, 100)]
        public int Lines { get; set; }

        public static IEnumerable<string> Serializers()
        {
            yield return "Newtonsoft";
#if NET11_0_OR_GREATER
            yield return "SystemTextJson";
#endif
        }

        [GlobalSetup]
        public void Setup()
        {
            var typeRegistry = new DefaultMessageTypeRegistry();
            _serDes = Serializer switch
            {
                "Newtonsoft" => new NewtonsoftJsonMessageSerDes(typeRegistry),
#if NET11_0_OR_GREATER
                "SystemTextJson" => new SystemTextJsonMessageSerDes(typeRegistry),
#endif
                _ => throw new ArgumentException($"Unknown serializer {Serializer}")
            };

            // Amounts are multiples of 0.25, which a double holds exactly: NBB 11.0.3 and earlier, the Newtonsoft serializer
            // reads numbers as doubles before converting them to decimal, and since .NET 11 that conversion keeps the
            // double's binary error (1234.56m arrives as 1234.5599999999999454303178936), which would fail the
            // round-trip check. #307 makes it read decimals exactly.
            _message = new OrderCreated(
                Guid.NewGuid(), "Contoso Retail SRL", 1234.5m, new DateTime(2026, 12, 11, 10, 30, 0, DateTimeKind.Utc), true,
                Enumerable.Range(1, Lines)
                    .Select(i => new OrderLine($"SKU-{i:D6}", $"Product number {i} with a short description", i % 7 + 1, 19.75m + i * 0.25m))
                    .ToList());

            _envelope = new MessagingEnvelope(Headers(), _message);
            _envelopeBytes = _serDes.SerializeMessageEnvelope(new MessagingEnvelope(Headers(), _message));

            var (payloadBytes, additionalHeaders) = _serDes.SerializePayload(_message);
            _payloadBytes = payloadBytes;
            _payloadHeaders = Headers();
            foreach (var (key, value) in additionalHeaders)
                _payloadHeaders[key] = value;

            Check(_serDes.DeserializeMessageEnvelope<OrderCreated>(_envelopeBytes).Payload);
            Check(_serDes.DeserializePayload<OrderCreated>(_payloadBytes, _payloadHeaders));
        }

        [Benchmark]
        public byte[] SerializeEnvelope() => _serDes.SerializeMessageEnvelope(_envelope);

        [Benchmark]
        public MessagingEnvelope<OrderCreated> DeserializeEnvelope() =>
            _serDes.DeserializeMessageEnvelope<OrderCreated>(_envelopeBytes);

        [Benchmark]
        public byte[] SerializePayload() => _serDes.SerializePayload(_message).payloadBytes;

        [Benchmark]
        public OrderCreated DeserializePayload() =>
            _serDes.DeserializePayload<OrderCreated>(_payloadBytes, _payloadHeaders);

        private static Dictionary<string, string> Headers() => new()
        {
            [MessagingHeaders.MessageId] = Guid.NewGuid().ToString(),
            [MessagingHeaders.PublishTime] = new DateTime(2026, 12, 11, 10, 30, 0, DateTimeKind.Utc).ToString("O"),
            [MessagingHeaders.Source] = "Orders.Api",
            [MessagingHeaders.CorrelationId] = Guid.NewGuid().ToString()
        };

        private void Check(OrderCreated deserialized)
        {
            var expected = _message with { Lines = null };
            var actual = deserialized with { Lines = null };
            if (actual != expected || deserialized.Lines.Count != Lines || deserialized.Lines[^1] != _message.Lines[^1])
                throw new InvalidOperationException(
                    $"{Serializer} did not round-trip the message.{Environment.NewLine}Expected: {expected}, " +
                    $"CreatedAt kind {expected.CreatedAt.Kind}, last line {_message.Lines[^1]}{Environment.NewLine}" +
                    $"Actual: {actual}, CreatedAt kind {actual.CreatedAt.Kind}, " +
                    $"{deserialized.Lines.Count} lines, last line {deserialized.Lines[^1]}");
        }
    }
}
