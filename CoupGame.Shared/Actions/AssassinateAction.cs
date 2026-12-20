using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Actions
{
    public class AssassinateAction : IActionInfo
    {
        public string Id
        {
            get { return "Assassinate"; }
        }

        public int Cost { get { return 3; } }
        public bool RequiresTarget { get { return true; } }
        public bool RequiresResponseWindow { get { return true; } }
        public bool CanBeChallenged { get { return true; } }

        public bool CanExecute(GameTable table, string playerId, string? targetId)
        {
            CoupPlayerState? actor = table.Find(playerId);
            CoupPlayerState? target = table.Find(targetId);

            return actor != null
                && actor.Coins >= Cost
                && target != null
                && playerId != targetId;
        }

        public void Execute(GameTable table, string playerId, string? targetId)
        {
            table.LossQueue.Add(targetId!);
        }
    }
}
