# process manager
we need two packages, one for building the definitions, using a fluent api, and the second one is the runtime, which runs those definitions

## NuGet install
```cmd
dotnet add package NBB.ProcessManager.Definition
dotnet add package NBB.ProcessManager.Runtime
```

The runtime does not depend on a mediator library. Events are dispatched to the definitions in-process by an adapter package:
* [`NBB.ProcessManager.Mediator`](./NBB.ProcessManager.Mediator#readme) - `services.AddProcessManagerMediatorHandlers()` (source generated [Mediator](https://github.com/martinothamar/Mediator))
* [`NBB.ProcessManager.MediatR`](./NBB.ProcessManager.MediatR#readme) - `services.AddProcessManagerMediatRHandlers()` ([MediatR](https://github.com/jbogard/MediatR))

```csharp
services
    .AddProcessManager(typeof(OrderProcessManager).Assembly)
    .AddProcessManagerMediatorHandlers();
```

Timeout messages are published directly to the message bus.

## Persistence and serialization
Process instances are event sourced: they are stored through the event store registered with `AddEventStore`, so they are serialized with the serializer chosen there (`UseNewtownsoftJson` or `UseSystemTextJson`).

Each instance has its own stream, `{definition type}:{data type}:{identity}`, where the identity (what the definition's correlation returns) is serialized by an *IInstanceIdentitySerializer*, chosen by *ProcessManagerOptions.UseBackwardCompatibleInstanceIdentitySerializer*, a backward compatibility flag that is on by default:
* `true` (default) - *NewtonsoftJsonInstanceIdentitySerializer*, Newtonsoft.Json, the stream ids of older NBB versions
* `false` - *SystemTextJsonInstanceIdentitySerializer*, System.Text.Json with its default options

```csharp
services.AddProcessManager(o => o.UseBackwardCompatibleInstanceIdentitySerializer = false, typeof(OrderProcessManager).Assembly);
```

The two write the same stream ids for Guid, integer and plain ASCII string identities, and different ones for strings with escaped characters (non-ASCII, `+ < > & '`) and for decimals and doubles (`10` instead of `10.0`). An instance started under such an identity is not found after switching, so switch only when no such instance is still running. The identity serializer and the event store serializer are independent: either can be switched without the other.

## Creating a simple definition 
First we have to define the data struct in this case `OrderState` which is a container that will be persisted, then you have to specify how 
we correlate events that will come through your process manager, then you can buid using the api a flow of sending command and events or 
waiting for other events. 

```csharp
 public record struct OrderState(int OrderNumber);
 
 public class OrderProcessManager : AbstractDefinition<OrderState>
 {
     public OrderProcessManager()
     {
         Event<OrderCreated>(configurator => configurator.CorrelateById(orderCreated => orderCreated.OrderId));

         StartWith<OrderCreated>()
             .PublishEvent((orderCreated, data) => new OrderReceivedEvent())
             .SendCommand((orderCreated, data) => new DoPaymentCommand())
             .Complete();
      }
 }
```


## Waiting for an event or timeout  
there are cases where you send a command and want to wait for the pm to complete in a specific amount of time, let's say we want to wait 2 day for 
a payment to be processed, if the instance does not closes in a day, then a specific timeout event (`OrderPaymentExpired`) will be published 

```csharp
   When<OrderPaymentCreated>()
     .SendCommand((orderCreated, data) => ...)
     .Schedule((created, data) => new OrderPaymentExpired(), TimeSpan.FromDays(2));
```

## Upgrading process definitions
You must create a new version of a process definition if you need to perform changes such as:
* Changing the `State` type of the process
* Modifying the steps (add or delete steps)
* Changes to a step (such as state update logic)

 The old versions of the process definition must be preserved because otherwise the already running processes will fail to complete.
 Old versions should be marked with `[ObsoleteProcess]` attribute. This ensures that the definition will not be used for starting new processes.

 ```csharp
public class OrderProcessManager
{
    public class V2 : AbstractDefinition<V2.OrderProcessManagerData>
    {
        public record struct OrderProcessManagerData(Guid OrderId, bool IsPaid);

        public V2()
        {
            Event<OrderCreated>(builder => builder.CorrelateById(orderCreated => orderCreated.OrderId));

            StartWith<OrderCreated>()
                .PublishEvent((orderCreated, data) => new OrderReceivedEvent())
                .SetState((received, state) => state.Data with { OrderId = Guid.NewGuid() })
                .Complete();
        }
    }

    [ObsoleteProcess]
    public class V1 : AbstractDefinition<V1.OrderProcessManagerData>
    {
        public record struct OrderProcessManagerData(string OrderId);

        public V1(IMapper mapper)
        {
            Event<OrderCreated>(builder => builder.CorrelateById(orderCreated => orderCreated.OrderId));

            StartWith<OrderCreated>()
                .SetState((received, state) => state.Data with { OrderId = Guid.NewGuid().ToString() })
                .Complete();
        }
    }
}
 ```
