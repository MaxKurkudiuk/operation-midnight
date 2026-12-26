using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using OperationMidnight.Api.Hubs;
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
builder.Services.AddHostedService<GameTimerWorker>();

// Хендлери IPuzzleHandler реєструються як singleton'и в міру створення кімнат
// (Етапи 4–6); на Етапі 1 колекція хендлерів порожня.

var app = builder.Build();

app.UseCors("AllowFrontend");
app.MapHub<GameHub>("/hubs/game");

app.Run();
