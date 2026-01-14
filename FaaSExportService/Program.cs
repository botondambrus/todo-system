using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { ok = true, service = "FaaSExportService" }));

app.MapGet("/export/json", async (IConfiguration cfg) =>
{
    var tasks = await FetchTasksFromService(cfg);
    if (tasks == null)
        return Results.Problem("Could not fetch tasks");

    var json = JsonSerializer.Serialize(tasks, new JsonSerializerOptions { WriteIndented = true });
    return Results.Content(json, "application/json", Encoding.UTF8);
});

app.MapGet("/export/csv", async (IConfiguration cfg) =>
{
    var tasks = await FetchTasksFromService(cfg);
    if (tasks == null)
        return Results.Problem("Could not fetch tasks");

    var csv = new StringBuilder();
    csv.AppendLine("ID,Title,Status,CreatedAt");

    foreach (var task in tasks)
    {
        csv.AppendLine($"{task.Id},\"{task.Title.Replace("\"", "\"\"")}\",{task.Status},{task.CreatedAtUtc:yyyy-MM-dd HH:mm:ss}");
    }

    return Results.Content(csv.ToString(), "text/csv", Encoding.UTF8);
});

app.MapGet("/stats", async (IConfiguration cfg) =>
{
    var tasks = await FetchTasksFromService(cfg);
    if (tasks == null)
        return Results.Problem("Could not fetch tasks");

    var stats = new
    {
        Total = tasks.Count,
        Created = tasks.Count(t => t.Status == "Created"),
        Processing = tasks.Count(t => t.Status == "Processing"),
        Done = tasks.Count(t => t.Status == "Done"),
        CompletionRate = tasks.Count > 0 ? (double)tasks.Count(t => t.Status == "Done") / tasks.Count : 0,
        OldestTask = tasks.OrderBy(t => t.CreatedAtUtc).FirstOrDefault()?.CreatedAtUtc,
        NewestTask = tasks.OrderByDescending(t => t.CreatedAtUtc).FirstOrDefault()?.CreatedAtUtc
    };

    return Results.Ok(stats);
});

app.Run();

static async Task<List<TaskDto>?> FetchTasksFromService(IConfiguration cfg)
{
    var baseUrl = cfg["TaskService:BaseUrl"];
    if (string.IsNullOrWhiteSpace(baseUrl))
        return null;

    using var http = new HttpClient();

    try
    {
        var res = await http.GetAsync($"{baseUrl}/tasks");
        if (!res.IsSuccessStatusCode)
            return null;

        var json = await res.Content.ReadAsStringAsync();
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        return JsonSerializer.Deserialize<List<TaskDto>>(json, options);
    }
    catch
    {
        return null;
    }
}

record TaskDto(int Id, string Title, string Status, DateTime CreatedAtUtc);
