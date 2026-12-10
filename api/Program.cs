using Api.Middleware;
using Application;
using Infrastructure;
using Infrastructure.Identity;
using Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Layers
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Web
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddAuthorization();

// Allow the React app to call the API
const string FrontendCors = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCors, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Create/upgrade the database tables and the demo account.
await app.Services.InitialiseDatabaseAsync();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // JSON spec at /openapi/v1.json
}

app.UseHttpsRedirection();
app.UseCors(FrontendCors);
app.UseAuthentication();
app.UseAuthorization();

// Built-in account endpoints: /api/auth/register, /api/auth/login, /api/auth/refresh, ...
app.MapGroup("/api/auth").WithTags("Auth").MapIdentityApi<ApplicationUser>();
app.MapControllers();

app.Run();
