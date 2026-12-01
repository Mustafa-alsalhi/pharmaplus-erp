using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using PharmaPlus.API.Health;
using PharmaPlus.API.Middleware;
using PharmaPlus.Application;
using PharmaPlus.Infrastructure;
using PharmaPlus.Infrastructure.Persistence;
using PharmaPlus.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "PharmaPlus Enterprise API",
        Version = "v1",
        Description = "Multi-Tenant Enterprise Pharmacy Management, ERP, POS & Double-Entry Accounting API"
    });
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

builder.Services.AddCors(options =>
{
    options.AddPolicy("PharmaPlusCors", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:4200"];
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PharmaPlusDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
        await DatabaseSeeder.SeedSystemRolesAndPermissionsAsync(scope.ServiceProvider);
        await DatabaseSeeder.SeedDevelopmentDemoAsync(scope.ServiceProvider);
    }
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "PharmaPlus API v1"));
}

app.UseHttpsRedirection();
app.UseCors("PharmaPlusCors");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();

public partial class Program;
