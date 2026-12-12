using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Api;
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
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddAuthorization();
builder.Services.AddAppRateLimits();
builder.Services.AddHealthChecks();

// Hosts like Render sit in front of the app and handle HTTPS; trust the headers they add
// so the app knows the original request was HTTPS and sees the real client IP (for rate limits).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Allow the React app to call the API
const string FrontendCors = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCors, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Create/upgrade the database tables.
await app.Services.InitialiseDatabaseAsync();

app.UseForwardedHeaders();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi(); // JSON spec at /openapi/v1.json
}

app.UseHttpsRedirection();
app.UseCors(FrontendCors);
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

// Built-in account endpoints: /api/auth/register, /api/auth/login, /api/auth/refresh, ...
app.MapGroup("/api/auth").WithTags("Auth").MapIdentityApi<ApplicationUser>();
app.MapControllers();
app.MapHealthChecks("/health"); // used by the host to check the app is up

app.Run();
