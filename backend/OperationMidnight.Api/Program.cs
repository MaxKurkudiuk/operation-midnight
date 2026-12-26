using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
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
app.MapHub<GameHub>("/hubs/game");

app.Run();
