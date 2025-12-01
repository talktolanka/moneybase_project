using Mb.Chat.Domain.Agents;
using System.Collections.Generic;

namespace Mb.Chat.Domain.Teams;

public static class TeamFactory
{
    public static Team CreateTeamA()
    {
        var agents = new List<Agent>
        {
            new Agent("A-TL-1",  AgentSeniority.TeamLead) { IsOnShift = true },
            new Agent("A-MID-1", AgentSeniority.Mid)      { IsOnShift = true },
            new Agent("A-MID-2", AgentSeniority.Mid)      { IsOnShift = true },
            new Agent("A-JNR-1", AgentSeniority.Junior)   { IsOnShift = true }
        };

        return new Team("TeamA", agents);
    }

    public static Team CreateOverflowTeam()
    {
        var agents = new List<Agent>();

        for (int i = 1; i <= 6; i++)
        {
            agents.Add(new Agent($"O-JNR-{i}", AgentSeniority.Junior)
            {
                IsOnShift = true
            });
        }

        return new Team("Overflow", agents);
    }
}
