using System.Text;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("cors", policy =>
    {
        policy
            .WithOrigins("http://localhost:5500")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddSignalR()
    .AddStackExchangeRedis(builder.Configuration["Redis:ConnectionString"]!);

builder.Services.AddHostedService<RabbitStatusChangedConsumer>();

var app = builder.Build();

app.UseCors("cors");

app.MapGet("/health", () => Results.Ok(new { ok = true, service = "NotificationService" }));
app.MapHub<TaskHub>("/hubs/tasks");

app.Run();

public class TaskHub : Hub { }

public sealed class RabbitStatusChangedConsumer : BackgroundService
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<RabbitStatusChangedConsumer> _log;
    private readonly IHubContext<TaskHub> _hub;

    public RabbitStatusChangedConsumer(IConfiguration cfg, ILogger<RabbitStatusChangedConsumer> log, IHubContext<TaskHub> hub)
    {
        _cfg = cfg;
        _log = log;
        _hub = hub;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        return Task.Run(() =>
        {
            var host = _cfg["Rabbit:Host"]!;
            var exchange = _cfg["Rabbit:Exchange"]!;
            var queue = _cfg["Rabbit:Queue"]!;
            var routingKey = _cfg["Rabbit:RoutingKey"]!;

            var factory = new ConnectionFactory { HostName = host, DispatchConsumersAsync = true };
            using var conn = factory.CreateConnection();
            using var ch = conn.CreateModel();

            ch.ExchangeDeclare(exchange, ExchangeType.Direct, durable: true);
            ch.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
            ch.QueueBind(queue, exchange, routingKey);

            ch.BasicQos(0, 10, false);

            var consumer = new AsyncEventingBasicConsumer(ch);
            consumer.Received += async (_, ea) =>
            {
                try
                {
                    var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                    _log.LogInformation("StatusChanged event: {Json}", json);

                    await _hub.Clients.All.SendAsync("taskUpdated", json, stoppingToken);

                    ch.BasicAck(ea.DeliveryTag, false);
                }
                catch (Exception ex)
                {
                    _log.LogError(ex, "Notification failed, requeueing...");
                    ch.BasicNack(ea.DeliveryTag, false, requeue: true);
                }
            };

            ch.BasicConsume(queue, autoAck: false, consumer);

            while (!stoppingToken.IsCancellationRequested)
                Thread.Sleep(500);
        }, stoppingToken);
    }
}
