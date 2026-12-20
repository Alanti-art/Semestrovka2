namespace CoupGame.Server
{
    public class GameResult
    {
        public string? Error { get; set; }

        public string ActionId { get; set; } = "";
        public string PlayerId { get; set; } = "";
        public string? TargetId { get; set; }

        public bool WaitingForResponses { get; set; }

        public CoupTypes.ResolveResult Resolved { get; set; }
    }
}
