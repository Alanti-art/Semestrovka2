using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Actions
{
    public interface IActionInfo
    {
        string Id { get; }
        int Cost { get; }
        bool RequiresTarget { get; }
        bool RequiresResponseWindow { get; }
        bool CanBeChallenged { get; }

        bool CanExecute(GameTable table, string playerId, string? targetId);
        void Execute(GameTable table, string playerId, string? targetId);
    }
}
