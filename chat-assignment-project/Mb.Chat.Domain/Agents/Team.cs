using System.Collections.Generic;

namespace Mb.Chat.Domain.Agents
{
    public sealed class Team
    {
        public string Name { get; }
        public IReadOnlyList<Agent> Agents { get; }

        public Team(string name, IReadOnlyList<Agent> agents)
        {
            // just set these, nothing fancy
            Name = name;
            Agents = agents;
        }
    }
}
