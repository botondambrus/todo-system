using Microsoft.EntityFrameworkCore;
using TaskService;
using TaskService.Models;
using System.Text;
using RabbitMQ.Client;
using Confluent.Kafka;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    var cs = builder.Configuration.GetConnectionString("MySql")!;
    opt.UseMySql(cs, ServerVersion.AutoDetect(cs));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.MapGet("/health", () => Results.Ok(new { ok = true, service = "TaskService" }));

app.MapGet("/tasks", async (AppDbContext db) =>
{
    var items = await db.Tasks.OrderByDescending(t => t.Id).ToListAsync();
    return Results.Ok(items);
});

app.MapPost("/tasks", async (AppDbContext db, CreateTaskReq req, IConfiguration cfg) =>
{
    if (string.IsNullOrWhiteSpace(req.Title))
        return Results.BadRequest(new { error = "Title is required" });

    var task = new TodoTask 
    { 
        Title = req.Title.Trim(), 
        Description = req.Description ?? "",
        AssignedTo = req.AssignedTo ?? "admin",
        Status = "Created" 
    };
    db.Tasks.Add(task);
    await db.SaveChangesAsync();

    PublishTaskCreated(task.Id, task.Title, cfg);

    await PublishKafkaEventAsync(new
    {
        type = "task.created",
        taskId = task.Id,
        title = task.Title,
        status = task.Status,
        tsUtc = DateTime.UtcNow
    }, cfg);

    return Results.Created($"/tasks/{task.Id}", task);
});

app.MapPut("/tasks/{id:int}/status", async (int id, AppDbContext db, string status, IConfiguration cfg) =>
{
    status = status.Trim();
    if (status is not ("Created" or "Processing" or "Done"))
        return Results.BadRequest(new { error = "Invalid status" });

    var task = await db.Tasks.FindAsync(id);
    if (task is null) return Results.NotFound();

    task.Status = status;
    task.CreatedAtUtc = task.CreatedAtUtc;
    await db.SaveChangesAsync();

    PublishTaskStatusChanged(task.Id, task.Title, task.Status, cfg);

    await PublishKafkaEventAsync(new
    {
        type = "task.status.changed",
        taskId = task.Id,
        status = task.Status,
        tsUtc = DateTime.UtcNow
    }, cfg);

    return Results.Ok(task);
});


static void PublishTaskCreated(int taskId, string title, IConfiguration cfg)
{
    var host = cfg["Rabbit:Host"]!;
    var exchange = cfg["Rabbit:Exchange"]!;
    var queue = cfg["Rabbit:Queue"]!;
    var routingKey = cfg["Rabbit:RoutingKey"]!;

    var factory = new ConnectionFactory { HostName = host };
    using var conn = factory.CreateConnection();
    using var ch = conn.CreateModel();

    ch.ExchangeDeclare(exchange, ExchangeType.Direct, durable: true);
    ch.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
    ch.QueueBind(queue, exchange, routingKey);

    var payload = System.Text.Json.JsonSerializer.Serialize(new { taskId, title });
    var body = Encoding.UTF8.GetBytes(payload);

    var props = ch.CreateBasicProperties();
    props.Persistent = true;

    ch.BasicPublish(exchange: exchange, routingKey: routingKey, basicProperties: props, body: body);
}

static void PublishTaskStatusChanged(int taskId, string title, string status, IConfiguration cfg)
{
    var host = cfg["Rabbit:Host"]!;
    var exchange = cfg["Rabbit:Exchange"]!;
    var queue = cfg["Rabbit:QueueStatusChanged"]!;
    var routingKey = cfg["Rabbit:RoutingKeyStatusChanged"]!;

    var factory = new ConnectionFactory { HostName = host };
    using var conn = factory.CreateConnection();
    using var ch = conn.CreateModel();

    ch.ExchangeDeclare(exchange, ExchangeType.Direct, durable: true);
    ch.QueueDeclare(queue, durable: true, exclusive: false, autoDelete: false);
    ch.QueueBind(queue, exchange, routingKey);

    var payload = System.Text.Json.JsonSerializer.Serialize(new
    {
        type = "task.status.changed",
        taskId,
        title,
        status,
        tsUtc = DateTime.UtcNow
    });

    var body = Encoding.UTF8.GetBytes(payload);

    var props = ch.CreateBasicProperties();
    props.Persistent = true;

    ch.BasicPublish(exchange: exchange, routingKey: routingKey, basicProperties: props, body: body);
}

static async Task PublishKafkaEventAsync(object evt, IConfiguration cfg)
{
    var servers = cfg["Kafka:BootstrapServers"]!;
    var topic = cfg["Kafka:Topic"]!;

    var config = new ProducerConfig { BootstrapServers = servers };
    using var producer = new ProducerBuilder<string, string>(config).Build();

    var json = System.Text.Json.JsonSerializer.Serialize(evt);

    await producer.ProduceAsync(topic, new Message<string, string>
    {
        Key = Guid.NewGuid().ToString("N"),
        Value = json
    });

    producer.Flush(TimeSpan.FromSeconds(2));
}

app.Run();

record CreateTaskReq(string Title, string Description, string AssignedTo);
