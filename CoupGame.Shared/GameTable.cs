using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared
{
    public class GameTable
    {
        public List<CoupPlayerState> Players { get; } = new List<CoupPlayerState>();

        public List<string> LossQueue { get; } = new List<string>();

        public string? ExchangeActorId { get; set; }

        public CoupPlayerState? Find(string? playerId)
        {
            foreach (CoupPlayerState player in Players)
            {
                if (player.PlayerId == playerId && player.IsAlive) return player;
            }
            return null;
        }
    }
}
