// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using NBB.EventStore.Abstractions;
using NBB.ProcessManager.Definition;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NBB.Core.Effects;
using System;
using Microsoft.Extensions.Logging;

namespace NBB.ProcessManager.Runtime.Persistence
{
    public class InstanceDataRepository : IInstanceDataRepository
    {
        private readonly IEventStore _eventStore;
        private readonly IInterpreter _interpreter;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IInstanceIdentitySerializer _identitySerializer;

        public InstanceDataRepository(IEventStore eventStore, IInterpreter interpreter, ILoggerFactory loggerFactory,
            IInstanceIdentitySerializer identitySerializer)
        {
            _eventStore = eventStore;
            _interpreter = interpreter;
            _loggerFactory = loggerFactory;
            _identitySerializer = identitySerializer ?? throw new ArgumentNullException(nameof(identitySerializer));
        }

        public async Task Save<TData>(Instance<TData> instance, CancellationToken cancellationToken = default)
            where TData:  IEquatable<TData>, new()
        {
            var events = instance.GetUncommittedChanges().ToList();
            var effect = instance.GetUncommittedEffect();
            var streamId = instance.GetStream();
            var aggregateLoadedAtVersion = instance.Version;
            instance.MarkChangesAsCommitted();

            await _eventStore.AppendEventsToStreamAsync(streamId, events, aggregateLoadedAtVersion, cancellationToken);
            await _interpreter.Interpret(effect, cancellationToken);
        }

        public async Task<Instance<TData>> Get<TData>(IDefinition<TData> definition, object identity, CancellationToken cancellationToken = default)
            where TData:  IEquatable<TData>, new()
        {
            var instance = new Instance<TData>(definition, _loggerFactory.CreateLogger<Instance<TData>>(), _identitySerializer);
            var streamId = instance.GetStreamFor(identity);
            instance.SetStream(streamId);
            var events = await _eventStore.GetEventsFromStreamAsync(streamId, instance.Version + 1, cancellationToken);
            if (events.Any())
                instance.LoadFromHistory(events);

            return instance;
        }
    }
}
