using System;
using System.Collections.Generic;

namespace CoupGame.Shared.Actions
{
    public static class GameActions
    {
        public static readonly IActionInfo Income = new IncomeAction();
        public static readonly IActionInfo Assassinate = new AssassinateAction();
        public static readonly IActionInfo Coup = new CoupAction();
        public static readonly IActionInfo Exchange = new ExchangeAction();
        public static readonly IActionInfo ForeignAid = new ForeignAidAction();
        public static readonly IActionInfo Steal = new StealAction();
        public static readonly IActionInfo Tax = new TaxAction();

        public static readonly IReadOnlyList<IActionInfo> All = new IActionInfo[]
            { Income, Assassinate, Coup, Exchange, ForeignAid, Steal, Tax };

        public static IActionInfo? Get(string? id)
        {
            foreach (IActionInfo action in All)
                if (action.Id == id) return action;
            return null;
        }
    }
}
