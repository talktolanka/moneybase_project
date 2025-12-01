using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

namespace Mb.Chat.Api.Services
{
    public interface IChatQueuePublisher
    {
        Task PublishAsync(string sessionId, CancellationToken ct = default);
    }

    public sealed class RabbitMqChatQueuePublisher : IChatQueuePublisher, IDisposable
    {
        private readonly IConnection _conn;
        private readonly IModel _ch; // the channel thing
        private const string QName = "mb-chat-requests";

        public RabbitMqChatQueuePublisher()
        {
            // read from env.. if missing just use defaults
            var host = Environment.GetEnvironmentVariable("MB_RABBITMQ_HOST") ?? "localhost";
            var user = Environment.GetEnvironmentVariable("MB_RABBITMQ_USER") ?? "guest";
            var pass = Environment.GetEnvironmentVariable("MB_RABBITMQ_PASS") ?? "guest";

            var f = new ConnectionFactory()
            {
                HostName = host,
                UserName = user,
                Password = pass,
                DispatchConsumersAsync = true // not sure but leaving it
            };

            _conn = f.CreateConnection();
            _ch = _conn.CreateModel();

            // make sure queue exists, basic stuff
            _ch.QueueDeclare(
                queue: QName,
                durable: true,
                exclusive: false,
                autoDelete: false
            );
        }

        public Task PublishAsync(string sessionId, CancellationToken ct = default)
        {
            // just wrap id in json.. nothing fancy
            var payload = JsonSerializer.Serialize(new { sessionId = sessionId });
            var bytes = Encoding.UTF8.GetBytes(payload);

            var p = _ch.CreateBasicProperties();
            p.Persistent = true; // persis so it dont disappear

            _ch.BasicPublish(
                exchange: "",
                routingKey: QName,
                basicProperties: p,
                body: bytes
            );

            return Task.CompletedTask;
        }

        public void Dispose()
        {
            // try close. if fail then ok
            try
            {
                _ch?.Close();
                _conn?.Close();
            }
            catch
            {
                // ignore, its fine
            }

            _ch?.Dispose();
            _conn?.Dispose();
        }
    }
}
