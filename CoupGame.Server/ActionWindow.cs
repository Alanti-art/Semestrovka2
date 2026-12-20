using CoupGame.Shared.Actions;
using CoupGame.Shared.Cards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static CoupGame.Server.CoupTypes;

namespace CoupGame.Server
{
    public class ActionWindow
    {
        public string? ActorId { get; set; }
        public IActionInfo? Action { get; set; }

        public string? TargetId { get; set; }


        public string? BlockerId { get; set; }
        public ICardInfo? BlockRole { get; set; }


        public List<string> WaitingPlayers { get; } = new();
        public Dictionary<string, string> PlayerResponses { get; } = new();


        public Dictionary<string, ICardInfo> BlockRoles { get; } = new();
    }
}
