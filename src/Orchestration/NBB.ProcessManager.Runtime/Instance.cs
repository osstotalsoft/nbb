// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using NBB.ProcessManager.Definition;
using NBB.ProcessManager.Runtime.Events;
using System;
using System.Collections.Generic;
using NBB.Core.Effects;
using Microsoft.Extensions.Logging;
using NBB.Core.Abstractions;
using Newtonsoft.Json;

namespace NBB.ProcessManager.Runtime
{
    public class Instance<TData>
        where TData : IEquatable<TData>, new()
    {
        private readonly IDefinition<TData> _definition;
        private readonly ILogger<Instance<TData>> _logger;

        public TData Data { get; private set; }
        public InstanceStates State { get; private set; }
        public object InstanceId { get; private set; }

        private readonly List<object> _changes = new();
        private Effect<Unit> _effect = Effect.Pure();
        public int Version { get; internal set; }

        public IEnumerable<object> GetUncommittedChanges() => _changes;
        public Effect<Unit> GetUncommittedEffect() => _effect;

        public Instance(IDefinition<TData> definition, ILogger<Instance<TData>> logger)
        {
            _definition = definition;
            _logger = logger;
            Data = new TData();
        }

        private void StartProcess<TEvent>(TEvent @event)
        {
            var eventType = typeof(TEvent);

            var starter = _definition.GetStarterPredicate<TEvent>()(@event, GetInstanceData());
            if (!starter)
                throw new Exception($"Definition {_definition.GetType().GetLongPrettyName()} does not accept eventType {eventType.GetLongPrettyName()} as a starter event.");

            var idSelector = _definition.GetCorrelationFilter<TEvent>();
            if (idSelector == null)
                throw new ArgumentNullException($"No correlation defined for eventType {eventType.GetLongPrettyName()} in definition {_definition.GetType().GetLongPrettyName()}");

            if (State != InstanceStates.NotStarted)
                throw new Exception($"Cannot start an instance which is in state {State}");

            var identity = idSelector(@event);
            Emit(new ProcessStarted(identity));
        }


        public void ProcessEvent<TEvent>(TEvent @event)
        {
            var starter = _definition.GetStarterPredicate<TEvent>()(@event, GetInstanceData());

            if (State == InstanceStates.NotStarted && starter)
            {
                if (_definition.IsObsolete())
                {
                    _logger.LogWarning($"Definition {_definition.GetType().GetLongPrettyName()} is obsolete and new process instances cannot be started.");
                    return;
                }

                StartProcess(@event);
            }

            if (State is InstanceStates.NotStarted or InstanceStates.Completed or InstanceStates.Aborted)
            {
                _logger.LogInformation($"Event of type {@event.GetType().GetLongPrettyName()} will be ignored for process {_definition.GetType().GetLongPrettyName()}. Instance is {State}.");
                return;
            }

            _effect = _effect.Then(_definition.GetEffectFunc<TEvent>()(@event, GetInstanceData()));

            Emit(new EventReceived(@event, @event.GetType().GetLongPrettyName()));

            var newData = _definition.GetSetStateFunc<TEvent>()(@event, GetInstanceData());
            if (!newData.Equals(Data))
            {
                Emit(new StateUpdated<TData>(newData));
            }

            if (_definition.GetCompletionPredicate<TEvent>()(@event, GetInstanceData()))
                Emit(new ProcessCompleted());
        }

        /// <summary>
        /// The events an instance emits. The switch in <see cref="ApplyChanges"/> must handle every case.
        /// </summary>
        private union InstanceEvent(ProcessStarted, EventReceived, StateUpdated<TData>, ProcessCompleted);

        private void ApplyChanges(InstanceEvent @event, bool isNew)
        {
            (State, InstanceId, Data) = @event switch
            {
                ProcessStarted processStarted => (InstanceStates.Started, processStarted.InstanceId, Data),
                EventReceived => (State, InstanceId, Data),
                StateUpdated<TData> stateUpdated => (State, InstanceId, stateUpdated.State),
                ProcessCompleted => (InstanceStates.Completed, InstanceId, Data),
            };

            if (isNew)
            {
                // Store the event record, never the union: the event store saves each change under its runtime type.
                _changes.Add(@event.Value);
            }
            else
                Version++;
        }

        private void Emit(InstanceEvent @event)
        {
            ApplyChanges(@event, true);
        }

        private static InstanceEvent FromHistory(object @event) => @event switch
        {
            ProcessStarted processStarted => processStarted,
            EventReceived eventReceived => eventReceived,
            StateUpdated<TData> stateUpdated => stateUpdated,
            ProcessCompleted processCompleted => processCompleted,
            _ => throw new Exception($"Event of type {@event.GetType().GetLongPrettyName()} could not be processed")
        };

        public string GetStreamFor(object identity)
        {
            return $"{_definition.GetType().FullName}:{Data.GetType().FullName}:{JsonConvert.SerializeObject(identity)}";
        }

        public string GetStream()
        {
            return GetStreamFor(InstanceId);
        }

        public void LoadFromHistory(IEnumerable<object> events)
        {
            foreach (var @event in events)
            {
                ApplyChanges(FromHistory(@event), false);
            }
        }

        private InstanceData<TData> GetInstanceData()
        {
            return new InstanceData<TData>(InstanceId, Data);
        }

        public void MarkChangesAsCommitted()
        {
            Version += _changes.Count;
            _changes.Clear();
            _effect = Effect.Pure();
        }
    }
}
