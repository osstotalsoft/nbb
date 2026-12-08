// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NBB.EventStore.Internal;
using Newtonsoft.Json.Converters;
using Xunit;

namespace NBB.EventStore.Tests
{
    public class SystemTextJsonEventStoreSerDesTests
    {
        public record TestEvent(long ContractId, long PartnerId, string Details);

        [Fact]
        public void Should_round_trip_an_event()
        {
            var sut = new SystemTextJsonEventStoreSerDes();
            var @event = new TestEvent(11232, 1122312, "ceva");

            var deserialized = sut.Deserialize(sut.Serialize(@event), typeof(TestEvent));

            deserialized.Should().Be(@event);
        }

        [Fact]
        public void Should_serialize_an_event_by_its_runtime_type()
        {
            object @event = new TestEvent(11232, 1122312, "ceva");

            new SystemTextJsonEventStoreSerDes().Serialize(@event).Should().Contain("\"Details\":\"ceva\"");
        }

        [Fact]
        public void Should_read_an_event_written_by_newtonsoft_json()
        {
            var @event = new TestEvent(11232, 1122312, "ceva");
            var json = new NewtonsoftJsonEventStoreSerDes().Serialize(@event);

            var deserialized = new SystemTextJsonEventStoreSerDes().Deserialize(json, typeof(TestEvent));

            deserialized.Should().Be(@event);
        }

        [Fact]
        public void Should_register_newtonsoft_json_with_its_converters()
        {
            var serDes = Resolve(es => es.UseNewtownsoftJson(new StringEnumConverter()));

            serDes.Should().BeOfType<NewtonsoftJsonEventStoreSerDes>();
            serDes.Serialize(new { Day = DayOfWeek.Monday }).Should().Be("{\"Day\":\"Monday\"}");
        }

        [Fact]
        public void Should_register_system_text_json_with_its_options()
        {
            var serDes = Resolve(es => es.UseSystemTextJson(o => o.PropertyNamingPolicy = JsonNamingPolicy.CamelCase));

            serDes.Should().BeOfType<SystemTextJsonEventStoreSerDes>();
            serDes.Serialize(new { Day = DayOfWeek.Monday }).Should().Be("{\"day\":1}");
        }

        [Fact]
        public void Should_register_system_text_json_with_its_default_options()
        {
            var serDes = Resolve(es => es.UseSystemTextJson());

            serDes.Serialize(new { Day = DayOfWeek.Monday }).Should().Be("{\"Day\":1}");
        }

        private static IEventStoreSerDes Resolve(Action<EventStoreOptionsBuilder> configure)
        {
            var services = new ServiceCollection();
            services.AddEventStore(configure);

            using var serviceProvider = services.BuildServiceProvider();

            return serviceProvider.GetRequiredService<IEventStoreSerDes>();
        }
    }
}
