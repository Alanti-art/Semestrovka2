using CoupGame.Shared.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{

    public class CaptainCard : ICardInfo
    {
        public string Id
        {
            get
            {
                return "Captain";
            }
        }
        public string RussianName
        {
            get { return "Капитан"; }
        }

        public string ImageFile
        {
            get { return "card_captain.png"; }
        }

        public IReadOnlyList<IActionInfo> Actions
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.Steal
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
