using CoupGame.Shared.Actions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{

    public class ContessaCard : ICardInfo
    {
        public string Id
        {
            get
            {
                return "Contessa";
            }
        }
        public string RussianName
        {
            get { return "Контесса"; }
        }

        public string ImageFile
        {
            get { return "card_contessa.png"; }
        }

        public IReadOnlyList<IActionInfo> Actions
        {
            get
            {
                return new IActionInfo[]
                {
                };
            }
        }

        public IReadOnlyList<IActionInfo> Blocks
        {
            get
            {
                return new IActionInfo[]
                {
                    GameActions.Assassinate
                };
            }
        }
    }

}
