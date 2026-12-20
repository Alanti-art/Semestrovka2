using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Actions
{
    public class IncomeAction : IActionInfo
    {
        public string Id
        {
            get { return "Income"; }
        }

        public int Cost
        {
            get { return 0; }
        }

        public bool RequiresTarget
        {
            get { return false; }
        }

        public bool RequiresResponseWindow
        {
            get { return false; }
        }

        public bool CanBeChallenged
        {
            get { return false; }
        }

        public bool CanExecute(
            GameTable table,
            string playerId,
            string? targetId)
        {
            return table.Find(playerId) != null
                && targetId == null;
        }

        public void Execute(GameTable table, string playerId, string? targetId)
        {
            table.Find(playerId)!.Coins += 1;
        }
    }
}
