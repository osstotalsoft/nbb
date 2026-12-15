# Messaging benchmarks

Compares the message serializers of NBB 10 on .NET 10 with those of NBB 11 on .NET 11 (Newtonsoft.Json and System.Text.Json).
Each target framework references the published `NBB.Messaging.Abstractions` package for its NBB version
(`Nbb10Version` and `Nbb11Version` in the project file).

Run each framework separately:

```
dotnet run -c Release -f net10.0 -- --filter "*"
dotnet run -c Release -f net11.0 -- --filter "*"
```

`MessageSerDesBenchmarks` measures the four serializer calls a message makes, for a message with 1 and with 100 order lines:

| Benchmark | Used by |
|---|---|
| `SerializeEnvelope` / `DeserializeEnvelope` | Transports that send the whole envelope (NATS, JetStream, in-process) |
| `SerializePayload` / `DeserializePayload` | Transports that send the payload and the headers separately (Rusi) |
