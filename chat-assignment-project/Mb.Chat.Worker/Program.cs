using Mb.Chat.Domain.Chats;
using Mb.Chat.Worker;
using Mb.Chat.Worker.Consumers;
using Mb.Chat.Worker.Services;
using StackExchange.Redis;

var builder = Host.CreateApplicationBuilder(args);

// Background worker
builder.Services.AddHostedService<Worker>();

// RabbitMQ consumer
builder.Services.AddSingleton<ChatRequestConsumer>();

// Redis connection
var redisHost = Environment.GetEnvironmentVariable("MB_REDIS_HOST") ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisHost)
);

// Redis-backed stores
builder.Services.AddSingleton<IChatSessionStore, RedisChatSessionStore>();
builder.Services.AddSingleton<IChatQueueStore, RedisChatQueueStore>();

var host = builder.Build();
host.Run();
