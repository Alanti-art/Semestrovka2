using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared
{
    public class GameMessage
    {
        public string Type { get; set; } = string.Empty;

        public string? Name { get; set; }

        public string? PlayerId { get; set; }

      
        public List<Player>? Players { get; set; }


        public string? Color { get; set; }
        public string? Error { get; set; }



        public string? Email { get; set; }
        public string? Action { get; set; }
        public string? TargetId { get; set; }
        public int CardIndex { get; set; }

        public List<PlayerView>? PlayerViews { get; set; }
        public List<string>? MyCards { get; set; }
        public string? CurrentPlayerId { get; set; }
        public string? PendingLoserId { get; set; }
        public string? WinnerId { get; set; }
        public string? Text { get; set; }


        public string? Role { get; set; }
        public string? Response { get; set; }
        public string? ActionPlayerId { get; set; }

        public bool NeedResponse { get; set; }

        public string? BlockerId { get; set; }
        public string? ExchangePlayerId { get; set; }



        public string? Phase { get; set; }
    }



}
