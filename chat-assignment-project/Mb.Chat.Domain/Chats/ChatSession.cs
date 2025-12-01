namespace Mb.Chat.Domain.Chats;

public sealed class ChatSession
{
    public string Id { get; init; } = default!;
    public ChatStatus Status { get; set; } = ChatStatus.Waiting;
    public string? AssignedAgentId { get; set; }
    public DateTime CreatedAtUtc { get; init; }
    public DateTime LastPollAtUtc { get; set; }
}
