// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NBB.Core.Effects;
using NBB.EventStore.InMemory;
using NBB.EventStore.Internal;
using NBB.ProcessManager.Definition.Builder;
using NBB.ProcessManager.Runtime;
using NBB.ProcessManager.Runtime.Persistence;
using NBB.ProcessManager.Tests.Events;
using Xunit;

namespace NBB.ProcessManager.Tests
{
    public class InstanceStreamTests
    {
        public static TheoryData<string> SerDes => new() { "Newtonsoft.Json", "System.Text.Json" };

        private static InstanceDataRepository CreateRepository(string serDes)
        {
            IEventStoreSerDes eventStoreSerDes = serDes == "Newtonsoft.Json"
                ? new NewtonsoftJsonEventStoreSerDes()
                : new SystemTextJsonEventStoreSerDes();

            return new InstanceDataRepository(
                new EventStore.EventStore(new InMemoryRepository(), eventStoreSerDes, NullLogger<EventStore.EventStore>.Instance),
                new Interpreter(Mock.Of<ISideEffectBroker>()),
                NullLoggerFactory.Instance,
                NewtonsoftJsonInstanceIdentitySerializer.Default);
        }

        // The InstanceId read back from ProcessStarted is whatever the serializer makes of an object
        // (a string for Newtonsoft.Json, a JsonElement for System.Text.Json): the stream must not be built from it.
        [Theory]
        [MemberData(nameof(SerDes))]
        public async Task Reloaded_instance_keeps_writing_to_its_stream(string serDes)
        {
            var repository = CreateRepository(serDes);
            var definition = new OrderProcessManager();
            var orderId = Guid.NewGuid();
            var cancellationToken = TestContext.Current.CancellationToken;

            var started = await repository.Get(definition, orderId, cancellationToken);
            started.ProcessEvent(new OrderCreated(orderId, 100, 0, 0));
            await repository.Save(started, cancellationToken);

            var reloaded = await repository.Get(definition, orderId, cancellationToken);
            reloaded.GetStream().Should().Be(started.GetStream());
            reloaded.ProcessEvent(new OrderPaymentCreated(orderId, 100, 0, 0));
            await repository.Save(reloaded, cancellationToken);

            var completed = await repository.Get(definition, orderId, cancellationToken);
            completed.State.Should().Be(InstanceStates.Completed);
            completed.Data.IsPaid.Should().BeTrue();
            // Both saves went to one stream: the second appended after the first, so the stream holds all six events.
            completed.Version.Should().Be(6);
        }

        private class OrderProcessManager : AbstractDefinition<OrderProcessManagerData>
        {
            public OrderProcessManager()
            {
                Event<OrderCreated>(configurator => configurator.CorrelateById(orderCreated => orderCreated.OrderId));
                Event<OrderPaymentCreated>(configurator =>
                    configurator.CorrelateById(orderPaymentCreated => orderPaymentCreated.OrderId));

                StartWith<OrderCreated>()
                    .SetState((@event, data) => data.Data with { OrderId = @event.OrderId });

                When<OrderPaymentCreated>()
                    .SetState((@event, data) => data.Data with { IsPaid = true })
                    .Complete();
            }
        }
    }
}
