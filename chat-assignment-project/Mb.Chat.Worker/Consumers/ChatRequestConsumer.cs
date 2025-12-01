using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace Mb.Chat.Worker.Consumers
{
    // this thing listens to the rabbitmq queue and just fires event when new stuff arrives
    public sealed class ChatRequestConsumer : IDisposable
    {
        private readonly IConnection _conn;
        private readonly IModel _ch;

        private const string QueueName = "mb-chat-requests";

        public event Func<string, Task>? OnMessage;

        public ChatRequestConsumer()
        {
            // not using any fancy config here. just env vars or fallback
            var host = Environment.GetEnvironmentVariable("MB_RABBITMQ_HOST") ?? "localhost";
            var user = Environment.GetEnvironmentVariable("MB_RABBITMQ_USER") ?? "guest";
            var pass = Environment.GetEnvironmentVariable("MB_RABBITMQ_PASS") ?? "guest";

            var f = new ConnectionFactory
            {
                HostName = host,
                UserName = user,
                Password = pass,
                DispatchConsumersAsync = false // keeping default for now
            };

            _conn = f.CreateConnection();
            _ch = _conn.CreateModel();

            // queue setup, nothing special
            _ch.QueueDeclare(
                queue: QueueName,
                durable: true,
                exclusive: false,
                autoDelete: false
            );
        }

        public void Start()
        {
            // consumer for receiving messages
            var cons = new EventingBasicConsumer(_ch);

            cons.Received += async (_, msg) =>
            {
                // convert bytes to json string
                var raw = Encoding.UTF8.GetString(msg.Body.ToArray());

                // i deserialize into a small dictionary since only sessionId needed
                Dictionary<string, string>? data = null;
                try
                {
                    data = JsonSerializer.Deserialize<Dictionary<string, string>>(raw);
                }
                catch
                {
                    // if json broken, nothing much to do. just skip
                }

                if (data != null && data.TryGetValue("sessionId", out var id))
                {
                    if (OnMessage != null)
                    {
                        await OnMessage(id);
                    }
                }

                // ack it anyway so it doesn't get stuck forever
                _ch.BasicAck(msg.DeliveryTag, false);
            };

            // start consuming the queue
            _ch.BasicConsume(
                queue: QueueName,
                autoAck: false,
                consumer: cons
            );
        }

        public void Dispose()
        {
            try
            {
                _ch.Close();
                _conn.Close();
            }
            catch
            {
                // probably complaining during shutdown, ignore
            }
            finally
            {
                _ch.Dispose();
                _conn.Dispose();
            }
        }
    }
}
