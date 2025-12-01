using Mb.Chat.Domain.Chats;
using StackExchange.Redis;
using System.Text.Json;

namespace Mb.Chat.Worker.Services
{
    // this thing basically stores chat sessions in redis
    public sealed class RedisChatSessionStore : IChatSessionStore
    {
        private readonly IDatabase _db;
        private readonly IServer _server;  // i need this for scanning keys

        public RedisChatSessionStore(IConnectionMultiplexer conn)
        {
            // just grab the db from redis, default one
            _db = conn.GetDatabase();

            // i just used the first endpoint, should work for local setup
            var ep = conn.GetEndPoints().First();
            _server = conn.GetServer(ep);
        }

        private static string Key(string id)
        {
            // all chat sessions stored with prefix
            return "chat:" + id;
        }

        public async Task SaveAsync(ChatSession session, CancellationToken ct = default)
        {
            // write whole thing as json (maybe heavy but ok for now)
            var json = JsonSerializer.Serialize(session);
            await _db.StringSetAsync(Key(session.Id), json);
        }

        public async Task<ChatSession?> GetAsync(string sessionId, CancellationToken ct = default)
        {
            var raw = await _db.StringGetAsync(Key(sessionId));
            if (raw.IsNullOrEmpty)
            {
                // session not there
                return null;
            }

            return JsonSerializer.Deserialize<ChatSession>(raw!);
        }

        public async Task UpdateLastPollAsync(string sessionId, DateTime whenUtc, CancellationToken ct = default)
        {
            // just updating last poll so worker knows user still alive
            var s = await GetAsync(sessionId, ct);
            if (s == null)
                return;

            s.LastPollAtUtc = whenUtc;
            await SaveAsync(s, ct);
        }

        public async Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken ct = default)
        {
            // scanning keys. i know it's not super efficient but enough for this test
            var keys = _server.Keys(pattern: "chat:*").ToArray();
            var list = new List<ChatSession>();

            foreach (var k in keys)
            {
                var raw = await _db.StringGetAsync(k);
                if (raw.IsNullOrEmpty)
                    continue;

                var v = JsonSerializer.Deserialize<ChatSession>(raw!);
                if (v != null)
                {
                    list.Add(v);
                }
            }

            return list;
        }
    }
}
