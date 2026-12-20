namespace XProtocol
{
    public enum XPacketType
    {
        Unknown,
        Handshake,
        Join,
        Players,
        Error,
        StartGame,
        Action,
        ChooseCard,
        GameState,
        Event,
        GameOver,
        Challenge,
        Block,
        Pass
    }
}
