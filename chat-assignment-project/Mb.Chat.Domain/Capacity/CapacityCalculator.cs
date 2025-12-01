using Mb.Chat.Domain.Agents;

namespace Mb.Chat.Domain.Capacity
{
    // just some small helper thing to figure out how many chats ppl can handle
    public static class CapacityCalculator
    {
        private const int BaseConcurrency = 10; // like a base number we use

        // this gives some weight based on senior level. i just guessed these values
        public static double GetMultiplier(AgentSeniority s)
        {
            switch (s)
            {
                case AgentSeniority.Junior:
                    return 0.4;
                case AgentSeniority.Mid:
                    return 0.6;
                case AgentSeniority.Senior:
                    return 0.8;
                case AgentSeniority.TeamLead:
                    return 0.5; // TL usually busy with other stuff also
                default:
                    return 0.4;
            }
        }

        // how many chats one person can take based on rank
        public static int GetAgentCapacity(Agent agent)
        {
            var raw = BaseConcurrency * GetMultiplier(agent.Seniority);
            // rounding down so we don't over count
            return (int)Math.Floor(raw);
        }

        // add up capacity of whole team. only agents marked "on shift" counted
        public static int GetTeamCapacity(Team team)
        {
            var total = 0;
            foreach (var a in team.Agents)
            {
                if (a.IsOnShift)
                {
                    total += GetAgentCapacity(a);
                }
            }

            return total;
        }

        // queue limit is like 1.5x of team capacity. simple rule
        public static int GetMaxQueueLength(int teamCapacity)
        {
            var limit = teamCapacity * 1.5;
            return (int)Math.Floor(limit);
        }
    }
}
