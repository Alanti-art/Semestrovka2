using CoupGame.Shared;
using System.Net.Sockets;
using System.Text.Json;
using static CoupGame.Server.CoupTypes;
using static GameState;

class ClientObject
{
    protected internal string Id { get; } = Guid.NewGuid().ToString();
    protected internal NetworkStream Stream { get; }

    TcpClient client;
    ServerObject server;

    private readonly SemaphoreSlim _sendLock = new(1, 1);   

    protected internal async Task SendAsync(string message)  
    {
        await _sendLock.WaitAsync();
        try
        {
            await MessageTransport.SendAsync(Stream, message);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public ClientObject(TcpClient tcpClient, ServerObject serverObject)
    {
        client = tcpClient;
        server = serverObject;
    

        Stream = client.GetStream();
    }

    public async Task ProcessAsync()
    {
        string? messange = null;
        Player? player = null;

        try
        {
            messange = await MessageTransport.ReadAsync(Stream);
            GameMessage? gameMessage = JsonSerializer.Deserialize<GameMessage>(messange);

            if (gameMessage.Type == "Join")
            {
                player = new Player
                {
                    Id = Id,
                    Name = gameMessage.Name,
                    Email = gameMessage.Email    
                };
                    
                var joined = await server.AddPlayerAsync(player);
                var currentPlayers = joined.Players;
                JoinError joinError = joined.Error;


                if (currentPlayers == null)
                {
                    string errorText;                                                      

                    switch (joinError)
                    {
                        case JoinError.GameFull:
                            errorText = "Достигнут лимит игроков.";
                            break;

                        case JoinError.EmailTaken:
                            errorText = "Игрок с такой почтой уже в игре.";
                            Console.WriteLine($"Повторная почта: {player.Email}");      
                            break;

                        case JoinError.NoFreeColor:
                            errorText = "Нет свободных цветов.";
                            break;

                        default:
                            errorText = "Не удалось войти в игру.";
                            break;
                    }

                    var error = new GameMessage { Type = "Error", Error = errorText };
                    await SendAsync(JsonSerializer.Serialize(error));
                    return;
                }

                Console.WriteLine($"{player.Name} вошел");

             
              
                var gameStateMessange = new GameMessage
                {
                    Type = "GameState",
                    Players = currentPlayers.ToList(),
                    
                };

                await SendAsync(JsonSerializer.Serialize(gameStateMessange));
            }


            while (true)
            {
                try
                {
                    messange = await MessageTransport.ReadAsync(Stream); 

                    if (messange == null) break;

                    gameMessage = JsonSerializer.Deserialize<GameMessage>(messange);

                   
                    switch (gameMessage.Type)
                    {
                        case "StartGame":
                            await server.StartGameAsync(Id);
                            break;

                        case "Action":
                            await server.DoActionAsync(
                                Id,
                                gameMessage.Action,
                                gameMessage.TargetId);
                            break;

                        case "ChooseCard":
                            await server.ChooseCardAsync(
                                Id,
                                gameMessage.CardIndex);
                            break;

                        case "Challenge":
                            await server.SubmitResponseAsync(Id, "Challenge", gameMessage.Role);
                            break;

                        case "Block":
                            await server.SubmitResponseAsync(Id, "Block", gameMessage.Role);
                            break;

                        case "Pass":
                            await server.SubmitResponseAsync(Id, "Pass", gameMessage.Role);
                            break;
                    }
                }
                catch
                {
                    break;
                }
            }

            messange = $"{player?.Name} покинул чат";
            Console.WriteLine(messange);
           
        }
        catch (Exception e)
        {
            Console.WriteLine(e.Message);
        }
        finally
        {
            server.RemoveConnection(Id);

            if (player != null)
            {
               
                await server.RemovePlayerAsync(player.Id);

                await server.PlayerLeftGameAsync(player.Id, player.Name ?? "");
            }
        }
    }

    protected internal void Close()
    {
        Stream.Close();
        client.Close();
    }
    
}