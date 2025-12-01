namespace Mb.Chat.Domain.Agents;

public sealed class Agent
{
    public string Id { get; }
    public AgentSeniority Seniority { get; }
    public bool IsOnShift { get; set; }
    public int ActiveChats { get; set; }

    public Agent(string id, AgentSeniority seniority)
    {
        Id = id;
        Seniority = seniority;
    }
}
