using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.FileProviders;
using OperationMidnight.Api.Hubs;
using OperationMidnight.Api.Puzzles;
using OperationMidnight.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddSignalR()
    .AddJsonProtocol(protocolOptions =>
    {
        protocolOptions.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        protocolOptions.PayloadSerializerOptions.PropertyNameCaseInsensitive = true;
        protocolOptions.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.Configure<GameOptions>(builder.Configuration.GetSection("Game"));

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

builder.Services.AddCors(corsOptions =>
{
    corsOptions.AddPolicy("AllowFrontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
});

builder.Services.AddSingleton<IRoomManager, RoomManager>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<GameTimerWorker>();

// Хендлери загадок реєструються як singleton'и (DI колекція передається в GameHub).
builder.Services.AddSingleton<IPuzzleHandler, Room1PuzzleHandler>();
builder.Services.AddSingleton<IPuzzleHandler, Room2PuzzleHandler>();
builder.Services.AddSingleton<IPuzzleHandler, Room3PuzzleHandler>();

var app = builder.Build();

app.UseCors("AllowFrontend");

// Бекенд також роздає продакшн-білд фронтенду (Frontend:DistPath в appsettings):
// вся гра на одному порті — це потрібно для локальної гри через тунель
// (scripts/run-tunnel.ps1): same-origin, відносний /hubs/game працює, CORS не потрібен.
// Якщо білда немає (напр. Docker-контейнер, де фронтенд роздає Nginx) — блок пропускається.
var frontendDist = builder.Configuration["Frontend:DistPath"];
PhysicalFileProvider? distProvider = null;
if (!string.IsNullOrWhiteSpace(frontendDist))
{
    var distRoot = Path.IsPathRooted(frontendDist)
        ? frontendDist
        : Path.GetFullPath(frontendDist, builder.Environment.ContentRootPath);
    if (Directory.Exists(distRoot))
    {
        distProvider = new PhysicalFileProvider(distRoot);
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = distProvider });
        app.UseStaticFiles(new StaticFileOptions { FileProvider = distProvider });
    }
}

app.MapHub<GameHub>("/hubs/game");

// SPA fallback: будь-який unmatched шлях (напр. deep-link ?room=КОД) — index.html.
if (distProvider is not null)
{
    app.MapFallbackToFile("index.html", new StaticFileOptions { FileProvider = distProvider });
}

app.Run();
