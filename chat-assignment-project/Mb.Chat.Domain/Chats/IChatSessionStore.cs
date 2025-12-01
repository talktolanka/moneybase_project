namespace Mb.Chat.Domain.Chats
{
    // this is like a small contract for saving and reading chat sessions.
    // i kept the names simple so its easy to understand
    public interface IChatSessionStore
    {
        // save or update a session. i usually just overwrite it
        Task SaveAsync(ChatSession session, CancellationToken ct = default);

        // get one session by id. returns null if not found
        Task<ChatSession?> GetAsync(string sessionId, CancellationToken ct = default);

        // update the last time the user called status API
        Task UpdateLastPollAsync(string sessionId, DateTime whenUtc, CancellationToken ct = default);

        // get all sessions (used by worker to check inactive ones)
        Task<IReadOnlyList<ChatSession>> GetAllAsync(CancellationToken ct = default);
    }
}
