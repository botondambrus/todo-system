# Securing a Microservices Architecture with JWT

## 1. Introduction to JWT

**JSON Web Token (JWT)** is an open standard (RFC 7519) that defines a compact and self-contained way for securely transmitting information between parties as a JSON object. This information can be verified and trusted because it is digitally signed.

In the context of the **Todo System**, JWTs are used for **Authentication** and **Authorization**.
- **Authentication**: Verifying the identity of the user (e.g., checking username/password).
- **Authorization**: Verifying if the user has permission to access a specific resource.

### Structure of a JWT
A JWT consists of three parts separated by dots (`.`):
1.  **Header**: Consists of the token type (JWT) and the signing algorithm (e.g., HMAC SHA256).
2.  **Payload**: Contains the claims. Claims are statements about an entity (typically, the user) and additional data (role, expiration).
3.  **Signature**: Used to verify the message wasn't changed along the way.

## 2. Architecture: The Gateway Pattern

The **Todo System** implements the **API Gateway Pattern**. The Gateway service acts as the single entry point for all client requests.

- **Centralized Authentication**: Instead of every microservice (TaskService, WorkerService) handling authentication logic, the **Gateway** handles it.
- **Token Generation**: The Gateway verifies credentials and issues the JWT.
- **Request Forwarding**: Validated requests are forwarded to downstream services.

## 3. Implementation Details

The implementation is primarily located in the `Gateway` service (`Gateway/Program.cs`).

### 3.1 Dependencies
The system uses the standard ASP.NET Core JWT bearer package:
- `Microsoft.AspNetCore.Authentication.JwtBearer`

### 3.2 Configuration (Program.cs)

First, the application is configured to support JWT Bearer authentication. The secret key, issuer, and audience are read from the configuration settings.

```csharp
// Gateway/Program.cs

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
            // The key used to sign the token
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            // Tolerance for checking expiration
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();
```

### 3.3 Token Generation (Login Endpoint)

A POST endpoint `/api/auth/login` is exposed to handle user login. This is where the token is actually created.

1.  **Validate Credentials**: Check if the username and password match.
2.  **Create Claims**: Add user information (Name, Role).
3.  **Sign Token**: Use the `SymmetricSecurityKey` to sign the token using HmacSha256.

```csharp
// Gateway/Program.cs

app.MapPost("/api/auth/login", (LoginReq req) =>
{
    // 1. Simple hardcoded validation for demonstration
    if (req.Username != "admin" || req.Password != "admin")
        return Results.Unauthorized();

    // 2. Define Claims
    var claims = new[]
    {
        new Claim(ClaimTypes.Name, req.Username),
        new Claim(ClaimTypes.Role, "User"),
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    // 3. Create the Token object
    var token = new JwtSecurityToken(
        issuer: issuer,
        audience: audience,
        claims: claims,
        expires: DateTime.UtcNow.AddHours(8), // Token valid for 8 hours
        signingCredentials: creds
    );

    // 4. Serialize to string
    var jwt = new JwtSecurityTokenHandler().WriteToken(token);
    
    return Results.Ok(new { token = jwt });
});
```

### 3.4 Protecting Routes

The `.RequireAuthorization()` extension method is used to protect specific endpoints. Even though the Gateway just forwards requests, it ensures that only authenticated users can reach the downstream services.

```csharp
// Example: Forwarding Task requests
app.MapGet("/api/tasks", async (IConfiguration cfg) =>
{
    // ... Implementation of forwarding ...
}).RequireAuthorization(); // <--- This enforces a valid JWT is present
```

## 4. Working Example

The system is fully operational. To test it:

1.  **Login**:
    -   **URL**: `POST /api/auth/login`
    -   **Body**: `{ "username": "admin", "password": "admin" }`
    -   **Response**: `{ "token": "eyJhbGciOiJIUzI..." }`

2.  **Access Protected Resource**:
    -   **URL**: `GET /api/tasks`
    -   **Header**: `Authorization: Bearer <your_token_here>`
    -   **Result**: 200 OK with list of tasks.

3.  **Access Without Token**:
    -   **URL**: `GET /api/tasks`
    -   **Result**: 401 Unauthorized.

This implementation ensures that the microservices are secure and that identity management is centralized in the Gateway.
