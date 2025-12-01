using Mb.Chat.Domain.Chats;
using StackExchange.Redis;
using System.Text.Json;

namespace Mb.Chat.Api.Services
{
    public sealed class RedisChatSessionStore : IChatSessionStore
    {
        private readonly IDatabase _rdb; // just redis db

        public RedisChatSessionStore(IConnectionMultiplexer conn)
        {
            // take db, its enough for api side stuff
            _rdb = conn.GetDatabase();
        }

        private static string MakeKey(string id)
        {
            return "chat:" + id; // simple key pattern
        }

        public async Task SaveAsync(ChatSession s, CancellationToken ct = default)
        {
            // dump json to redis, pretty basic
            var j = JsonSerializer.Serialize(s);
            await _rdb.StringSetAsync(MakeKey(s.Id), j);
        }

        public async Task<ChatSession?> GetAsync(string sessionId, CancellationToken ct = default)
        {
            var raw = await _rdb.StringGetAsync(MakeKey(sessionId));
            if (raw.IsNullOrEmpty)
                return null; // nothing found

            return JsonSerializer.Deserialize<ChatSession>(raw!);
        }

        public async Task UpdateLastPollAsync(string sessionId, DateTime whenUtc, CancellationToken ct = default)
        {
            // quick fetch and update
            var s = await GetAsync(sessionId, ct);
            if (s == null)
                return;

            s.LastPollAtUtc = whenUtc;
            await SaveAsync(s, ct);
        }

        // api doesnt need scan all keys, but interface force me do this
        public Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken ct = default)
        {
            return Task.FromResult<IReadOnlyList<ChatSession>>(Array.Empty<ChatSession>());
        }
    }
}
