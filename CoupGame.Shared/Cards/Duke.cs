
using CoupGame.Shared.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{
    public class DukeCard : ICardInfo
    {
        public string Id
        {
            get
            {
                return "Duke";
            }
        }
        public string RussianName
        {
            get { return "Герцог"; }
        }

        public string ImageFile
        {
            get { return "card_duke.png"; }
        }

        public IReadOnlyList<IActionInfo> Actions
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.Tax
                };
            }
        }

        public IReadOnlyList<IActionInfo> Blocks
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.ForeignAid
                };
            }
        }
    }
}
