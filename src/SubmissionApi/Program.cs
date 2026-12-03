using System.Text.Json.Serialization;
using GradingSystem.Shared.Data;
using GradingSystem.Shared.Messaging;
using Microsoft.EntityFrameworkCore;
using SubmissionApi.Endpoints;
using SubmissionApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddDbContext<GradingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddSingleton<ISubmissionEventPublisher, RabbitMqSubmissionPublisher>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

await DatabaseInitializer.EnsureInitializedAsync(app.Services, app.Logger);

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGradingEndpoints();

app.Run();
