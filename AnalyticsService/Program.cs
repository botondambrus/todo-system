using System.Collections.Concurrent;
using System.Text.Json;
using Confluent.Kafka;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<StatsStore>();
builder.Services.AddHostedService<KafkaConsumerWorker>();

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { ok = true, service = "AnalyticsService" }));
app.MapGet("/stats", (StatsStore store) => Results.Ok(store.GetSnapshot()));

app.Run();

sealed class StatsStore
{
    private long _created;
    private long _statusChanged;
    private readonly ConcurrentDictionary<string, long> _byStatus = new();

    public void OnEvent(string type, JsonElement root)
    {
        if (type == "task.created")
        {
            Interlocked.Increment(ref _created);
            var status = root.TryGetProperty("status", out var s) ? s.GetString() ?? "Created" : "Created";
            _byStatus.AddOrUpdate(status, 1, (_, v) => v + 1);
            return;
        }

        if (type == "task.status.changed")
        {
            Interlocked.Increment(ref _statusChanged);
            var status = root.TryGetProperty("status", out var s) ? s.GetString() ?? "Unknown" : "Unknown";
            _byStatus.AddOrUpdate(status, 1, (_, v) => v + 1);
        }
    }

    public object GetSnapshot() => new
    {
        createdEvents = Interlocked.Read(ref _created),
        statusChangedEvents = Interlocked.Read(ref _statusChanged),
        byStatus = _byStatus.OrderBy(kv => kv.Key).ToDictionary(kv => kv.Key, kv => kv.Value)
    };
}

sealed class KafkaConsumerWorker : BackgroundService
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<KafkaConsumerWorker> _log;
    private readonly StatsStore _store;

    public KafkaConsumerWorker(IConfiguration cfg, ILogger<KafkaConsumerWorker> log, StatsStore store)
    {
        _cfg = cfg;
        _log = log;
        _store = store;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() =>
        {
            var conf = new ConsumerConfig
            {
                BootstrapServers = _cfg["Kafka:BootstrapServers"]!,
                GroupId = _cfg["Kafka:GroupId"]!,
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = true
            };

            using var consumer = new ConsumerBuilder<string, string>(conf).Build();
            var topic = _cfg["Kafka:Topic"]!;
            consumer.Subscribe(topic);

            _log.LogInformation("Kafka consumer started. Topic={Topic}", topic);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var cr = consumer.Consume(stoppingToken);
                    if (cr?.Message?.Value is null) continue;

                    using var doc = JsonDocument.Parse(cr.Message.Value);
                    var root = doc.RootElement;

                    var type = root.TryGetProperty("type", out var t) ? t.GetString() ?? "unknown" : "unknown";
                    _store.OnEvent(type, root);

                    _log.LogInformation("Consumed event type={Type}", type);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex)
                {
                    _log.LogError(ex, "Kafka consume error");
                    Thread.Sleep(1000);
                }
            }
        }, stoppingToken);
    }
}
