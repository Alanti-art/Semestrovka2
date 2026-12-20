using CoupGame.Shared.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{

    public class AssassinCard : ICardInfo
    {
        public string Id
        {
            get
            {
                return "Assassin";
            }
        }
        public string RussianName
        {
            get { return "Убийца"; }
        }

        public string ImageFile
        {
            get { return "card_assassin.png"; }
        }

        public IReadOnlyList<IActionInfo> Actions
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.Assassinate
                };
            }
        }

        public IReadOnlyList<IActionInfo> Blocks
        {
            get
            {
                return new IActionInfo[]
                {
                };
            }
        }
    }

}
