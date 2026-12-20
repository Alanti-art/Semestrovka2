using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Actions
{

    public class StealAction : IActionInfo
    {
        public string Id
        {
            get { return "Steal"; }
        }

        public int Cost
        {
            get { return 0; }
        }

        public bool RequiresTarget
        {
            get { return true; }
        }

        public bool RequiresResponseWindow
        {
            get { return true; }
        }

        public bool CanBeChallenged
        {
            get { return true; }
        }

        public bool CanExecute(GameTable table, string playerId, string? targetId)
        {
            return table.Find(playerId) != null
                && table.Find(targetId) != null
            && playerId != targetId;
        }

        public void Execute(GameTable table, string playerId, string? targetId)
        {
            CoupPlayerState? actor = table.Find(playerId);
            CoupPlayerState? target = table.Find(targetId);

            if (actor == null || target == null)
                return;

            int stolen = Math.Min(2, target.Coins);
            target.Coins -= stolen;
            actor.Coins += stolen;
        }
    }

}
