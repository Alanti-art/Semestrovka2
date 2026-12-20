using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Actions
{
    public class CoupAction : IActionInfo
    {
        public string Id
        {
            get { return "Coup"; }
        }

        public int Cost { get { return 7; } }
        public bool RequiresTarget { get { return true; } }
        public bool RequiresResponseWindow { get { return false; } }
        public bool CanBeChallenged { get { return false; } }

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
