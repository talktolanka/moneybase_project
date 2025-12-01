using Mb.Chat.Domain.Agents;
using Mb.Chat.Domain.Capacity;
using Mb.Chat.Domain.Chats;
using Mb.Chat.Domain.Teams;

namespace Mb.Chat.Domain.Assignment;

public sealed class ChatAssignmentEngine
{
    private readonly Team _primaryTeam;
    private readonly Team _overflowTeam;

    private readonly Dictionary<AgentSeniority, int> _primaryIndex = new();
    private readonly Dictionary<AgentSeniority, int> _overflowIndex = new();

    private static readonly AgentSeniority[] PriorityOrder =
    {
        AgentSeniority.Junior,
        AgentSeniority.Mid,
        AgentSeniority.Senior,
        AgentSeniority.TeamLead
    };

    public ChatAssignmentEngine()
    {
        _primaryTeam  = TeamFactory.CreateTeamA();
        _overflowTeam = TeamFactory.CreateOverflowTeam();

        foreach (var s in PriorityOrder)
        {
            _primaryIndex[s]  = 0;
            _overflowIndex[s] = 0;
        }
    }

    public (bool accepted, string? agentId, bool overflowUsed) AssignChat(
        ChatSession session,
        int waitingQueueLength)
    {
        // Capacity and queue limit for primary team
        var primaryCapacity    = CapacityCalculator.GetTeamCapacity(_primaryTeam);
        var primaryQueueLimit  = CapacityCalculator.GetMaxQueueLength(primaryCapacity);

        // Reject immediately if queue exceeds allowed length
        if (waitingQueueLength > primaryQueueLimit)
            return (false, null, false);

        // Try assign to primary team
        var primaryAgent = TryAssignFromTeam(_primaryTeam, _primaryIndex);
        if (primaryAgent is not null)
        {
            primaryAgent.ActiveChats++;
            return (true, primaryAgent.Id, false);
        }

        // If primary cannot take this chat, try overflow
        var overflowAgent = TryAssignFromTeam(_overflowTeam, _overflowIndex);
        if (overflowAgent is not null)
        {
            overflowAgent.ActiveChats++;
            return (true, overflowAgent.Id, true);
        }

        // No agent available
        return (false, null, false);
    }

    private Agent? TryAssignFromTeam(Team team, Dictionary<AgentSeniority, int> indices)
    {
        foreach (var tier in PriorityOrder)
        {
            var agentsInTier = team.Agents
                .Where(a => a.IsOnShift && a.Seniority == tier)
                .ToList();

            if (agentsInTier.Count == 0)
                continue;

            var index = indices[tier] % agentsInTier.Count;

            for (var i = 0; i < agentsInTier.Count; i++)
            {
                var candidate = agentsInTier[(index + i) % agentsInTier.Count];
                var capacity  = CapacityCalculator.GetAgentCapacity(candidate);

                if (candidate.ActiveChats < capacity)
                {
                    indices[tier] = index + i + 1;
                    return candidate;
                }
            }
        }

        return null;
    }

    public void ReleaseAgent(string agentId)
    {
        var agent = _primaryTeam.Agents.FirstOrDefault(a => a.Id == agentId)
                 ?? _overflowTeam.Agents.FirstOrDefault(a => a.Id == agentId);

        if (agent != null && agent.ActiveChats > 0)
            agent.ActiveChats--;
    }
}
