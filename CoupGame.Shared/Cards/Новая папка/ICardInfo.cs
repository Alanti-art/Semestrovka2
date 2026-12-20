using CoupGame.Shared.Actions;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoupGame.Shared.Cards
{
    public interface ICardInfo
    {
        string Id { get; }
        string RussianName { get; }
        string ImageFile { get; }
        IReadOnlyList<IActionInfo> Actions { get; }
        IReadOnlyList<IActionInfo> Blocks { get; }
    }

}
