using CoupGame.Shared.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{

    public class AmbassadorCard : ICardInfo
    {
        public string Id
        {
            get
            {
                return "Ambassador";
            }
        }
        public string RussianName
        {
            get { return "Посол"; }
        }

        public string ImageFile
        {
            get { return "card_ambassador.png"; }
        }

        public IReadOnlyList<IActionInfo> Actions
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.Exchange
                };
            }
        }

        public IReadOnlyList<IActionInfo> Blocks
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.Steal
                };
            }
        }
    }

}
