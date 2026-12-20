using CoupGame.Shared;
using CoupGame.Shared.Actions;
using CoupGame.Shared.Cards;
using CoupGame.Server;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using static CoupGame.Server.CoupTypes;
using static GameState;

class ServerObject
{
    TcpListener tcpListener = new TcpListener(IPAddress.Any, 8888); 
    List<ClientObject> clients = new List<ClientObject>();

    private readonly SemaphoreSlim broadcastLock = new(1, 1);

    GameState gameState = new();
    GameEngine? engine = null;
    protected internal void RemoveConnection(string id)
    {
        
        ClientObject? client = clients.FirstOrDefault(c => c.Id == id);
     
        if (client != null) clients.Remove(client);
        client?.Close();
    }

 
    protected internal async Task ListenAsync()
    {
        try
        {
            tcpListener.Start();
            Console.WriteLine("Сервер запущен. Ожидание подключений...");

            while (true)
            {
                TcpClient tcpClient = await tcpListener.AcceptTcpClientAsync();

                ClientObject clientObject = new ClientObject(tcpClient, this);

                clients.Add(clientObject);

                _ = Task.Run(clientObject.ProcessAsync);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            DisconnectAllClients();
        }
    }

    protected internal async Task BroadcastMessageAsync(string message)
    {
        await broadcastLock.WaitAsync();
        try
        {
            foreach (var client in clients.ToList())
            {
                try                                                    
                {
                    await client.SendAsync(message);
                }
                catch { }
            }
        }
        finally
        {
            broadcastLock.Release();
        }
    }

 
    protected internal void DisconnectAllClients()
    {
        foreach (var client in clients)
        {
            client.Close(); 
        }
        tcpListener.Stop();
    }
    protected internal async Task<(List<Player>? Players, JoinError Error)> AddPlayerAsync(Player player)
    {
        await broadcastLock.WaitAsync();

        try
        {
            List<Player>? currentPlayers = gameState.AddPlayer(player, out JoinError error);
            if (currentPlayers == null) return (null, error);

            await SendPlayersListLockedAsync(currentPlayers);
            return (currentPlayers, JoinError.None);
        }
        finally
        {
            broadcastLock.Release();
        }
    }

    protected internal async Task<List<Player>> RemovePlayerAsync(string playerId)
    {
        await broadcastLock.WaitAsync();
        try
        {
            List<Player> left = gameState.RemovePlayer(playerId);

            if (left.Count == 0)
            {
                engine = null;
            }

            await SendPlayersListLockedAsync(left);
            return left;
        }
        finally
        {
            broadcastLock.Release();
        }
    }

    private async Task SendPlayersListLockedAsync(List<Player> players)
    {
        var update = new GameMessage { Type = "Players", Players = players };
        string json = JsonSerializer.Serialize(update);

        foreach (ClientObject client in clients.ToList())
        {
            try
            {
                await client.SendAsync(json);
            }
            catch { }
        }
    }

    

    protected internal async Task StartGameAsync(string clientId)
    {
        ClientObject? starter = FindClient(clientId);
        if (starter == null) return;

        if (engine != null && engine.IsGameOver == false)
        {
            await SendErrorAsync(starter, "Игра уже идёт.");
            return;
        }

        List<Player> lobbyPlayers = gameState.GetPlayers();
        if (lobbyPlayers.Count < 2)
        {
            await SendErrorAsync(starter, "Для игры нужно минимум 2 игрока.");
            return;
        }

       
        List<string> ids = new List<string>();
        foreach (Player p in lobbyPlayers)
        {
            ids.Add(p.Id);
        }

        engine = new GameEngine(ids);

        Console.WriteLine("Партия началась");
        await BroadcastEventAsync("Партия началась. Ходит " + GetPlayerName(engine.CurrentPlayerId));
        await SendGameStateToAllAsync();
    }

   
    protected internal async Task SendGameStateToAllAsync()
    {
        await broadcastLock.WaitAsync();
        try
        {
            foreach (ClientObject client in clients.ToList())
            {
                GameMessage message = BuildGameStateMessage(client.Id);
                try
                {
                    await client.SendAsync(JsonSerializer.Serialize(message));
                }
                catch { }
            }
        }
        finally
        {
            broadcastLock.Release();
        }
    }





    private async Task BroadcastEventAsync(string text)
    {
        GameMessage message = new GameMessage { Type = "Event", Text = text };
        await BroadcastMessageAsync(JsonSerializer.Serialize(message));
    }

    private async Task SendErrorAsync(ClientObject client, string text)
    {
        GameMessage message = new GameMessage { Type = "Error", Error = text };
        await client.SendAsync(JsonSerializer.Serialize(message));
    }





    private GameMessage BuildGameStateMessage(string forPlayerId)
    {
      
        if (engine == null)
        {
            return new GameMessage { Type = "GameState" };
        }


        var views = new List<PlayerView>();     
        var myCards = new List<string>();      

        foreach (CoupPlayerState state in engine.GetPlayers())
        {
            var view = new PlayerView
            {
                Id = state.PlayerId,
                Coins = state.Coins,
                CardsCount = state.Cards.Count,  
                IsAlive = state.IsAlive
            };

        
            Player? lobbyPlayer = FindLobbyPlayer(state.PlayerId);
            if (lobbyPlayer != null)
            {
                view.Name = lobbyPlayer.Name;
                view.Color = lobbyPlayer.Color;
            }
            else
            {
                view.Name = "Вышел из игры";     
                view.Color = "#808080";        
            }


            foreach (ICardInfo card in state.LostCards)
            {
                view.LostCards.Add(card.Id);
            }

            views.Add(view);

          
            if (state.PlayerId == forPlayerId)
            {
                foreach (ICardInfo card in state.Cards)
                {
                    myCards.Add(card.Id);
                }
            }
        }

        string? pendingActionName = null;
        if (engine.PendingAction != null)
        {
            pendingActionName = engine.PendingAction.Id;
        }

        string? blockRoleName = null;
        if (engine.BlockRole != null)
        {
            blockRoleName = engine.BlockRole.Id;
        }

        var gameStateMessage = new GameMessage
        {
            Type = "GameState",
            Phase = engine.Phase,

            PlayerId = forPlayerId,
            PlayerViews = views,
            MyCards = myCards,

            CurrentPlayerId = engine.CurrentPlayerId,
            PendingLoserId = engine.PendingLoserId,
            WinnerId = engine.WinnerId,
            Action = pendingActionName,
            ActionPlayerId = engine.PendingActionPlayerId,
            NeedResponse = engine.NeedsResponseFrom(forPlayerId),
            TargetId = engine.PendingTargetId,
            BlockerId = engine.BlockerId,
            Role = blockRoleName,
            ExchangePlayerId = engine.ExchangePlayerId
        };

        return gameStateMessage;
    }


    private string GetPlayerName(string playerId)
    {
        Player? p = FindLobbyPlayer(playerId);
        if (p == null) return "Игрок";
        return p.Name;
    }

   
    private Player? FindLobbyPlayer(string playerId)
    {
        foreach (Player p in gameState.GetPlayers())
        {
            if (p.Id == playerId) return p;
        }
        return null;
    }

   
    private ClientObject? FindClient(string clientId)
    {
        foreach (ClientObject c in clients.ToList())
        {
            if (c.Id == clientId) return c;
        }
        return null;
    }








    protected internal async Task DoActionAsync( string playerId, string? actionName, string? targetId)
    {
        ClientObject? client = FindClient(playerId);
        if (client == null)
            return;

        if (engine == null)
        {
            await SendErrorAsync(client, "Игра ещё не началась.");
            return;
        }

        GameResult result = engine.HandleAction(
            playerId,
            actionName,
            targetId);

        if (result.Error != null)
        {
            await SendErrorAsync(client, result.Error);
            return;
        }

        if (result.WaitingForResponses)
        {
            await BroadcastEventAsync(
                BuildDeclareText(
                    result.PlayerId,
                    result.ActionId,
                    result.TargetId));

            await BroadcastEventAsync(
                "Открыто окно ответов. Остальные игроки должны ответить.");

            await SendGameStateToAllAsync();
            return;
        }

        await BroadcastEventAsync(
            BuildActionText(
                result.PlayerId,
                result.ActionId,
                result.TargetId));

        await AnnouncePendingAsync();
        await AfterMoveAsync();
    }



    protected internal async Task SubmitResponseAsync(string playerId, string? responseName, string? roleName)
    {
        ClientObject? client = FindClient(playerId);
        if (client == null) return;

        if (engine == null)
        {
            await SendErrorAsync(client, "Игра ещё не началась.");
            return;
        }

        GameResult result = engine.HandleResponse(playerId, responseName, roleName);

        if (result.Error != null)
        {
            await SendErrorAsync(client, result.Error);
            return;
        }

        await BroadcastEventAsync(GetPlayerName(playerId) + " " + GetReactionText(responseName!));
        await AnnounceResolveAsync(result.Resolved);

        await AfterMoveAsync();
    }



    protected internal async Task ChooseCardAsync(string playerId, int cardIndex)
    {
        ClientObject? client = FindClient(playerId);
        if (client == null) return;

        if (engine == null)
        {
            await SendErrorAsync(client, "Игра ещё не началась.");
            return;
        }

        bool wasExchanging = engine.IsExchanging;

        string? result = engine.ChooseCard(playerId, cardIndex);



        if (result != null)
        {
            await SendErrorAsync(client, result);
            return;
        }

        if (wasExchanging)
        {
            if (engine.IsExchanging == false)
            {
                await BroadcastEventAsync(GetPlayerName(playerId) + " закончил обмен карт");
            }
        }
        else
        {
            await BroadcastEventAsync(GetPlayerName(playerId) + " теряет карту");
            await AnnouncePendingAsync();
        }

        await AfterMoveAsync();
    }

  
    private async Task AfterMoveAsync()
    {
        await SendGameStateToAllAsync();

        if (engine != null && engine.IsGameOver && engine.WinnerId != null)
        {
            string winnerName = GetPlayerName(engine.WinnerId);

            var gameOverMessage = new GameMessage
            {
                Type = "GameOver",
                WinnerId = engine.WinnerId,
                Text = "Победил " + winnerName
            };

            Console.WriteLine("Победил " + winnerName);
            await BroadcastMessageAsync(JsonSerializer.Serialize(gameOverMessage));
        }
    }

  
   
   
 
    protected internal async Task PlayerLeftGameAsync(string playerId, string playerName)
    {
        if (engine == null || engine.IsGameOver) return;

        engine.RemovePlayer(playerId);

        await BroadcastEventAsync(playerName + " вышел из игры");

        ResolveResult resolved = engine.ResolveResponses();
        await AnnounceResolveAsync(resolved);

        await AfterMoveAsync();
    }

    private string GetReactionText(string reaction)
    {
        if (reaction == Reaction.Challenge) return "оспаривает";
        if (reaction == Reaction.Block) return "блокирует";
        return "пропускает";
    }

    private string GetRoleName(ICardInfo card)
    {
        return card.RussianName;
    }




    private string BuildDeclareText(string playerId, string? actionId, string? targetId)
    {
        string name = GetPlayerName(playerId);
        string targetName = "";
        if (targetId != null)
        {
            targetName = GetPlayerName(targetId);
        }

        if (actionId == "Tax") return name + " берёт налог (заявляет Герцога)";
        if (actionId == "ForeignAid") return name + " просит помощь (+2 монеты)";
        if (actionId == "Assassinate") return name + " хочет убить " + targetName + " (заявляет Убийцу)";
        if (actionId == "Steal") return name + " хочет украсть монеты у " + targetName + " (заявляет Капитана)";
        return name + " меняет карты (заявляет Посла)";
    }

    private string BuildActionText(string playerId, string? actionId, string? targetId)
    {
        string name = GetPlayerName(playerId);

        if (actionId == "Income") return name + " берёт доход (+1 монета)";
        if (actionId == "ForeignAid") return name + " берёт помощь (+2 монеты)";
        if (actionId == "Tax") return name + " берёт налог (+3 монеты)";
        

        string targetName = "";
        if (targetId != null)
        {
            targetName = GetPlayerName(targetId);
        }
        return name + " делает переворот против " + targetName;
    }








    
    private string GetEffectText(IActionInfo action, string actorName, string targetName)
    {
        if (action.Id == "Tax") return actorName + " получает 3 монеты";
        if (action.Id == "ForeignAid") return actorName + " получает 2 монеты";
        if (action.Id == "Assassinate") return targetName + " теряет карту (убийство)";
        if (action.Id == "Steal") return actorName + " забирает монеты у " + targetName;
        return actorName + " меняет карты";
    }

    private async Task AnnounceResolveAsync(ResolveResult resolved)
    {
        if (engine == null)
        {
            return;
        }
        if (resolved == ResolveResult.NotReadyOrNotAlive)
        {
            return;
        }

        string actorName = "";
        if (engine.LastActorId != null)
        {
            actorName = GetPlayerName(engine.LastActorId);
        }

        string targetName = "";
        if (engine.LastTargetId != null)
        {
            targetName = GetPlayerName(engine.LastTargetId);
        }

        string blockerName = "";
        if (engine.LastBlockerId != null)
        {
            blockerName = GetPlayerName(engine.LastBlockerId);
        }

        string reactorName = "";
        if (engine.ReactorId != null)
        {
            reactorName = GetPlayerName(engine.ReactorId);
        }

        IActionInfo? action = engine.LastAction;

        string claimName = "";

        if (action != null)
        {
            foreach (ICardInfo card in GameCards.All)
            {
                foreach (IActionInfo cardAction in card.Actions)
                {
                    if (cardAction.Id == action.Id)
                    {
                        claimName = GetRoleName(card);
                    }
                }
            }
        }

        string blockRoleName = "";
        if (engine.LastBlockRole != null) blockRoleName = GetRoleName(engine.LastBlockRole);

        string effectText = action == null ? "" : GetEffectText(action, actorName, targetName);

        switch (resolved)
        {
            case ResolveResult.ActionDone:
                await BroadcastEventAsync($"Никто не возразил. {effectText}");
                break;

            case ResolveResult.BlockWindowOpened:
                await BroadcastEventAsync($"{blockerName} блокирует ({blockRoleName}). {actorName} может оспорить блокировку");
                break;

            case ResolveResult.ActionBlocked:
                await BroadcastEventAsync($"{actorName} принял блокировку. Действие отменено");
                break;

            case ResolveResult.ChallengeFailed:
                await BroadcastEventAsync($"{reactorName} оспорил зря: у {actorName} есть {claimName}. {reactorName} теряет карту");
                await BroadcastEventAsync(effectText);
                break;

            case ResolveResult.ChallengeSucceeded:
                await BroadcastEventAsync($"{reactorName} раскрыл блеф: у {actorName} нет {claimName}. {actorName} теряет карту, действие отменено");
                break;

            case ResolveResult.BlockChallengeFailed:
                await BroadcastEventAsync($"{actorName} оспорил зря: у {blockerName} есть {blockRoleName}. {actorName} теряет карту, действие отменено");
                break;

            case ResolveResult.BlockChallengeSucceeded:
                await BroadcastEventAsync($"{actorName} раскрыл блеф: у {blockerName} нет {blockRoleName}. {blockerName} теряет карту");
                await BroadcastEventAsync(effectText);
                break;
        }


        await AnnouncePendingAsync();
    }

    private async Task AnnouncePendingAsync()
    {
        if (engine == null) return;

        if (engine.PendingLoserId != null)
        {
            await BroadcastEventAsync(GetPlayerName(engine.PendingLoserId) + " выбирает, какую карту потерять");
        }

        if (engine.IsExchanging && engine.ExchangePlayerId != null)
        {
            await BroadcastEventAsync(GetPlayerName(engine.ExchangePlayerId) + " выбирает карты для обмена");
        }
    }

}