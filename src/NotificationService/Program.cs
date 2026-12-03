using System.Text.Json.Serialization;
using GradingSystem.Shared.Data;
using GradingSystem.Shared.Messaging;
using Microsoft.EntityFrameworkCore;
using NotificationService.Hubs;
using NotificationService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddDbContext<GradingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddHostedService<GradedSubmissionConsumer>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var app = builder.Build();

await DatabaseInitializer.EnsureInitializedAsync(app.Services, app.Logger);

app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "NotificationService" }));

app.MapGet("/students/{studentId:guid}/notifications", async (
    Guid studentId,
    GradingDbContext db,
    CancellationToken ct) =>
{
    var logs = await db.NotificationLogs
        .AsNoTracking()
        .Where(n => n.StudentId == studentId)
        .OrderByDescending(n => n.CreatedAt)
        .Take(50)
        .ToListAsync(ct);

    return Results.Ok(logs);
});

app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
