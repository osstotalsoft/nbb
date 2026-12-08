// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NBB.Core.Effects;
using NBB.EventStore.InMemory;
using NBB.EventStore.Internal;
using NBB.ProcessManager.Definition.Builder;
using NBB.ProcessManager.Runtime;
using NBB.ProcessManager.Runtime.Persistence;
using Xunit;

namespace NBB.ProcessManager.Tests
{
    public class InstanceIdentitySerializerTests
    {
        public record OrderStarted(decimal OrderNumber);

        public record struct OrderData;

        private class OrderProcessManager : AbstractDefinition<OrderData>
        {
            public OrderProcessManager()
            {
                Event<OrderStarted>(configurator => configurator.CorrelateById(e => e.OrderNumber));
                StartWith<OrderStarted>();
            }
        }

        private static string IdentityPartOf(string stream) => stream[(stream.LastIndexOf(':') + 1)..];

        [Fact]
        public void Stream_id_uses_the_newtonsoft_json_identity_serializer()
        {
            var instance = new Instance<OrderData>(new OrderProcessManager(), NullLogger<Instance<OrderData>>.Instance,
                NewtonsoftJsonInstanceIdentitySerializer.Default);

            IdentityPartOf(instance.GetStreamFor(10m)).Should().Be("10.0");
        }

        [Fact]
        public void Stream_id_uses_the_given_identity_serializer()
        {
            var instance = new Instance<OrderData>(new OrderProcessManager(), NullLogger<Instance<OrderData>>.Instance,
                SystemTextJsonInstanceIdentitySerializer.Default);

            IdentityPartOf(instance.GetStreamFor(10m)).Should().Be("10");
        }

        [Fact]
        public void System_text_json_writes_the_same_stream_ids_as_newtonsoft_json_for_guid_and_integer_identities()
        {
            var systemTextJson = SystemTextJsonInstanceIdentitySerializer.Default;
            var newtonsoftJson = NewtonsoftJsonInstanceIdentitySerializer.Default;

            foreach (var identity in new object[] { Guid.NewGuid(), 42, 42L, "plain-ascii" })
            {
                systemTextJson.Serialize(identity).Should().Be(newtonsoftJson.Serialize(identity));
            }
        }

        [Fact]
        public async Task Repository_builds_stream_ids_with_its_identity_serializer()
        {
            var repository = new InstanceDataRepository(
                new EventStore.EventStore(new InMemoryRepository(), new SystemTextJsonEventStoreSerDes(), NullLogger<EventStore.EventStore>.Instance),
                new Interpreter(Mock.Of<ISideEffectBroker>()),
                NullLoggerFactory.Instance,
                SystemTextJsonInstanceIdentitySerializer.Default);
            var definition = new OrderProcessManager();
            var cancellationToken = TestContext.Current.CancellationToken;

            var started = await repository.Get(definition, 10m, cancellationToken);
            started.ProcessEvent(new OrderStarted(10m));
            await repository.Save(started, cancellationToken);
            var reloaded = await repository.Get(definition, 10m, cancellationToken);

            IdentityPartOf(started.GetStream()).Should().Be("10");
            reloaded.State.Should().Be(InstanceStates.Started);
            reloaded.GetStream().Should().Be(started.GetStream());
        }

        [Fact]
        public void Registers_newtonsoft_json_by_default()
        {
            var services = new ServiceCollection();
            services.AddProcessManager(typeof(InstanceIdentitySerializerTests).Assembly);

            using var serviceProvider = services.BuildServiceProvider();

            serviceProvider.GetRequiredService<IInstanceIdentitySerializer>()
                .Should().BeOfType<NewtonsoftJsonInstanceIdentitySerializer>();
        }

        [Fact]
        public void Registers_system_text_json_when_the_backward_compatibility_flag_is_off()
        {
            var services = new ServiceCollection();
            services.AddProcessManager(o => o.UseBackwardCompatibleInstanceIdentitySerializer = false,
                typeof(InstanceIdentitySerializerTests).Assembly);

            using var serviceProvider = services.BuildServiceProvider();

            serviceProvider.GetRequiredService<IInstanceIdentitySerializer>()
                .Should().BeOfType<SystemTextJsonInstanceIdentitySerializer>();
        }

        [Fact]
        public void Registers_newtonsoft_json_when_the_options_leave_the_flag_on()
        {
            var services = new ServiceCollection();
            services.AddProcessManager(_ => { }, typeof(InstanceIdentitySerializerTests).Assembly);

            using var serviceProvider = services.BuildServiceProvider();

            serviceProvider.GetRequiredService<IInstanceIdentitySerializer>()
                .Should().BeOfType<NewtonsoftJsonInstanceIdentitySerializer>();
        }
    }
}
