using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace WorkerService;

public class Worker(IConfiguration cfg, ILogger<Worker> log) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory { HostName = cfg["Rabbit:Host"]! };
        var conn = factory.CreateConnection();
        var ch = conn.CreateModel();

        var exchange = cfg["Rabbit:Exchange"]!;
        var queue = cfg["Rabbit:Queue"]!;
        var rk = cfg["Rabbit:RoutingKey"]!;

        ch.ExchangeDeclare(exchange, ExchangeType.Direct, durable: true);
        ch.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
        ch.QueueBind(queue, exchange, rk);

        ch.BasicQos(0, 1, false);

        var consumer = new EventingBasicConsumer(ch);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());
                var msg = JsonSerializer.Deserialize<TaskCreated>(json);

                if (msg is null)
                {
                    ch.BasicAck(ea.DeliveryTag, false);
                    return;
                }

                log.LogInformation("Received task.created: #{Id} {Title}", msg.taskId, msg.title);

                await UpdateStatus(msg.taskId, "Processing", stoppingToken);

                await SendFakeEmail(msg.taskId, msg.title, stoppingToken);

                await UpdateStatus(msg.taskId, "Done", stoppingToken);

                ch.BasicAck(ea.DeliveryTag, false);
            }
            catch (Exception ex)
            {
                log.LogError(ex, "Worker failed, requeueing...");
                ch.BasicNack(ea.DeliveryTag, false, requeue: true);
            }
        };

        ch.BasicConsume(queue, autoAck: false, consumer);
        return Task.CompletedTask;
    }

    private async Task UpdateStatus(int id, string status, CancellationToken ct)
    {
        var baseUrl = cfg["TaskService:BaseUrl"]!;
        using var http = new HttpClient();

        var url = $"{baseUrl}/tasks/{id}/status?status={Uri.EscapeDataString(status)}";
        var res = await http.PutAsync(url, content: null, ct);
        res.EnsureSuccessStatusCode();
    }

    private async Task SendFakeEmail(int taskId, string title, CancellationToken ct)
    {
        log.LogInformation(
            "[FAKE EMAIL] To=user@example.com | Subject=Task completed | Body=Task #{Id}: {Title}",
            taskId,
            title
        );
        await Task.Delay(5000, ct);
    }

    private record TaskCreated(int taskId, string title);
}
