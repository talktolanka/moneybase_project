using Mb.Chat.Api.Services;
using Mb.Chat.Domain.Chats;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// add controllers (usual stuff)
builder.Services.AddControllers();

// swagger, good for testing so keeping it
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// get redis from env or use local. hope its correct
var redisHost = Environment.GetEnvironmentVariable("MB_REDIS_HOST") ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisHost)
);

// store for sessions in redis
builder.Services.AddSingleton<IChatSessionStore, RedisChatSessionStore>();

// rabbitmq pub for sending chat msgs to worker
builder.Services.AddSingleton<IChatQueuePublisher, RabbitMqChatQueuePublisher>();

var app = builder.Build();

// show swagger only when in dev
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// dont want https redirect in local, so i kind of skip it
app.Use((ctx, nxt) => nxt());

app.MapControllers();

app.Run();
