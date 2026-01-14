using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);


var jwtKey = builder.Configuration["Jwt:Key"]!;
var issuer = builder.Configuration["Jwt:Issuer"]!;
var audience = builder.Configuration["Jwt:Audience"]!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new
{
    ok = true,
    service = "Gateway",
    instance = Environment.GetEnvironmentVariable("INSTANCE_NAME") ?? "gateway"
}));

app.MapPost("/api/auth/login", (LoginReq req) =>
{
    if (req.Username != "admin" || req.Password != "admin")
        return Results.Unauthorized();

    var claims = new[]
    {
        new Claim(ClaimTypes.Name, req.Username),
        new Claim(ClaimTypes.Role, "User"),
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: issuer,
        audience: audience,
        claims: claims,
        expires: DateTime.UtcNow.AddHours(8),
        signingCredentials: creds
    );

    var jwt = new JwtSecurityTokenHandler().WriteToken(token);
    return Results.Ok(new { token = jwt });
});

app.MapGet("/api/tasks", async (IConfiguration cfg) =>
{
    var baseUrl = cfg["TaskService:BaseUrl"]!;
    using var http = new HttpClient();

    var res = await http.GetAsync($"{baseUrl}/tasks");
    var body = await res.Content.ReadAsStringAsync();

    return Results.Content(
        body,
        contentType: res.Content.Headers.ContentType?.ToString() ?? "application/json",
        statusCode: (int)res.StatusCode
    );
}).RequireAuthorization();

app.MapPost("/api/tasks", async (HttpContext ctx, IConfiguration cfg) =>
{
    var baseUrl = cfg["TaskService:BaseUrl"]!;
    var reqBody = await new StreamReader(ctx.Request.Body).ReadToEndAsync();

    using var http = new HttpClient();

    var res = await http.PostAsync(
        $"{baseUrl}/tasks",
        new StringContent(reqBody, Encoding.UTF8, "application/json")
    );

    var resBody = await res.Content.ReadAsStringAsync();

    return Results.Content(
        resBody,
        contentType: res.Content.Headers.ContentType?.ToString() ?? "application/json",
        statusCode: (int)res.StatusCode
    );
}).RequireAuthorization();

app.MapPut("/api/tasks/{id:int}/status", async (int id, string status, IConfiguration cfg) =>
{
    var baseUrl = cfg["TaskService:BaseUrl"]!;
    using var http = new HttpClient();

    var url = $"{baseUrl}/tasks/{id}/status?status={Uri.EscapeDataString(status)}";
    var res = await http.PutAsync(url, content: null);

    var body = await res.Content.ReadAsStringAsync();

    return Results.Content(
        body,
        contentType: res.Content.Headers.ContentType?.ToString() ?? "application/json",
        statusCode: (int)res.StatusCode
    );
}).RequireAuthorization();


app.MapGet("/api/export/json", async (IConfiguration cfg) =>
{
    var baseUrl = cfg["FaaSExport:BaseUrl"]!;
    using var http = new HttpClient();

    var res = await http.GetAsync($"{baseUrl}/export/json");
    var body = await res.Content.ReadAsStringAsync();

    return Results.Content(body, "application/json", statusCode: (int)res.StatusCode);
}).RequireAuthorization();

app.MapGet("/api/export/csv", async (IConfiguration cfg) =>
{
    var baseUrl = cfg["FaaSExport:BaseUrl"]!;
    using var http = new HttpClient();

    var res = await http.GetAsync($"{baseUrl}/export/csv");
    var body = await res.Content.ReadAsStringAsync();

    return Results.Content(body, "text/csv", statusCode: (int)res.StatusCode);
}).RequireAuthorization();

app.MapGet("/api/stats", async (IConfiguration cfg) =>
{
    var baseUrl = cfg["FaaSExport:BaseUrl"]!;
    using var http = new HttpClient();

    var res = await http.GetAsync($"{baseUrl}/stats");
    var body = await res.Content.ReadAsStringAsync();

    return Results.Content(body, "application/json", statusCode: (int)res.StatusCode);
}).RequireAuthorization();

app.MapGet("/api/analytics/stats", async () =>
{
    using var http = new HttpClient();
    var res = await http.GetAsync("http://analytics:5004/stats");
    var body = await res.Content.ReadAsStringAsync();

    return Results.Content(
        body,
        contentType: res.Content.Headers.ContentType?.ToString() ?? "application/json",
        statusCode: (int)res.StatusCode
    );
}).RequireAuthorization();

app.Run();

record LoginReq(string Username, string Password);
