using StackExchange.Redis;

namespace Mb.Chat.Worker.Services
{
    // small interface for queue stuff, not too fancy
    public interface IChatQueueStore
    {
        Task EnqueueAsync(string sessionId, CancellationToken ct = default);
        Task<string?> DequeueAsync(CancellationToken ct = default);
        Task<long> GetLengthAsync(CancellationToken ct = default);
    }

    public sealed class RedisChatQueueStore : IChatQueueStore
    {
        private readonly IDatabase _db;
        private const string QueueName = "chat:queue"; // redis list key basically

        public RedisChatQueueStore(IConnectionMultiplexer con)
        {
            // no special config, just grab the db
            _db = con.GetDatabase();
        }

        public Task EnqueueAsync(string sessionId, CancellationToken ct = default)
        {
            // i push items on the right side, so older msgs stay left
            return _db.ListRightPushAsync(QueueName, sessionId);
        }

        public async Task<string?> DequeueAsync(CancellationToken ct = default)
        {
            // pop from left, so first come first serve
            var raw = await _db.ListLeftPopAsync(QueueName);
            if (raw.IsNullOrEmpty)
            {
                // nothing there
                return null;
            }

            return raw!;
        }

        public Task<long> GetLengthAsync(CancellationToken ct = default)
        {
            // just checking how many waiting chats there are
            return _db.ListLengthAsync(QueueName);
        }
    }
}
