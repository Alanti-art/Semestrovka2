    using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{
    public static class GameCards
    {
        public static readonly ICardInfo Duke = new DukeCard();
        public static readonly ICardInfo Assassin = new AssassinCard();
        public static readonly ICardInfo Captain = new CaptainCard();
        public static readonly ICardInfo Ambassador = new AmbassadorCard();
        public static readonly ICardInfo Contessa = new ContessaCard();

        public static readonly IReadOnlyList<ICardInfo> All = new ICardInfo[]
            { Duke, Assassin, Captain, Ambassador, Contessa };

        public static ICardInfo? Get(string? id)
        {
            foreach (ICardInfo card in All)
                if (card.Id == id) return card;
            return null;
        }
    }
}
