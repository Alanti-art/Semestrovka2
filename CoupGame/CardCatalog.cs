
using CoupGame.Shared.Cards;

namespace CoupGame
{
    public static class CardCatalog
    {
        public static ICardInfo? Get(string? card)
        {
            return GameCards.Get(card);
        }

        public static string RussianName(string? card)
        {
            return Get(card)?.RussianName ?? card ?? "";
        }

        public static string ImageFile(string? card)
        {
            return Get(card)?.ImageFile ?? "card_back.png";
        }
    }
}
