// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Text.Json;
using FluentAssertions;
using Newtonsoft.Json;
using Xunit;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace NBB.Domain.Tests
{
    public class SystemTextJsonSingleValueObjectConverterTests
    {
        public record TaskAssigned(TaskId TaskId, StringId Assignee);

        private static readonly JsonSerializerOptions Options = new()
        {
            Converters = { new SystemTextJsonSingleValueObjectConverter() }
        };

        private static readonly JsonSerializerSettings NewtonsoftSettings = new()
        {
            Converters = { new SingleValueObjectConverter() }
        };

        [Fact]
        public void Should_serialize_identity_as_its_value()
        {
            var identity = new TaskId();

            JsonSerializer.Serialize(identity, Options).Should().Be(JsonSerializer.Serialize(identity.Value));
        }

        [Fact]
        public void Should_deserialize_identity_through_its_non_public_constructor()
        {
            var value = Guid.NewGuid();

            var identity = JsonSerializer.Deserialize<TaskId>(JsonSerializer.Serialize(value), Options);

            identity.Value.Should().Be(value);
        }

        [Fact]
        public void Should_serialize_value_object_with_null_value()
        {
            JsonSerializer.Serialize(new StringId(null), Options).Should().Be("null");
        }

        [Fact]
        public void Should_deserialize_null_through_the_constructor_like_the_newtonsoft_converter()
        {
            var identity = JsonSerializer.Deserialize<StringId>("null", Options);

            identity.Should().Be(JsonConvert.DeserializeObject<StringId>("null", NewtonsoftSettings));
            identity.Value.Should().BeNull();
        }

        [Fact]
        public void Should_write_the_same_json_as_the_newtonsoft_converter()
        {
            var @event = new TaskAssigned(new TaskId(), new StringId("ana"));

            JsonSerializer.Serialize(@event, Options).Should().Be(JsonConvert.SerializeObject(@event, NewtonsoftSettings));
        }

        [Fact]
        public void Should_read_what_the_newtonsoft_converter_wrote()
        {
            var @event = new TaskAssigned(new TaskId(), new StringId("ana"));

            var deserialized = JsonSerializer.Deserialize<TaskAssigned>(JsonConvert.SerializeObject(@event, NewtonsoftSettings), Options);

            deserialized.Should().Be(@event);
        }
    }
}
