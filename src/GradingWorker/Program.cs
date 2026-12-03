using GradingSystem.Shared.Data;
using GradingSystem.Shared.Messaging;
using GradingWorker;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<GradingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(RabbitMqOptions.SectionName));

builder.Services.AddHostedService<GradingBackgroundService>();

var host = builder.Build();

using (var loggerFactory = LoggerFactory.Create(b => b.AddConsole()))
{
    var logger = loggerFactory.CreateLogger("GradingWorker.Startup");
    await DatabaseInitializer.EnsureInitializedAsync(host.Services, logger);
}

await host.RunAsync();
