using CoupGame.Shared.Cards;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared
{
    public class CoupPlayerState
    {
        public string PlayerId { get; set; } = string.Empty;
        public int Coins { get; set; } = 2;
        public List<ICardInfo> Cards { get; } = new List<ICardInfo>();
        public List<ICardInfo> LostCards { get; } = new List<ICardInfo>();

        public bool IsAlive
        {
            get { return Cards.Count > 0; }
        }
    }
}
