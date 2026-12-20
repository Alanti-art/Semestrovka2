using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CoupGame.Shared;
using CoupGame.Shared.Actions;
using CoupGame.Shared.Cards;
using static CoupGame.Server.CoupTypes;

namespace CoupGame.Server
{
    public class GameEngine
    {
        private readonly object _lock = new();
        Random random = new Random();


        private readonly List<ICardInfo> deck = new();
        private readonly GameTable table = new();

        private int currentIndex = 0;

        public string? WinnerId { get; private set; }

        public string Phase { get; private set; } = GamePhase.AwaitingAction;

        public string? PendingLoserId { get; private set; }



        private ActionWindow window = new ActionWindow();

        public string? PendingActionPlayerId { get { return window.ActorId; } }
        public IActionInfo? PendingAction { get { return window.Action; } }
        public string? PendingTargetId { get { return window.TargetId; } }
        public string? BlockerId { get { return window.BlockerId; } }
        public ICardInfo? BlockRole { get { return window.BlockRole; } }







        public string? ReactorId { get; private set; }


        public string? LastActorId { get; private set; }
        public IActionInfo? LastAction { get; private set; }
        public string? LastTargetId { get; private set; }
        public string? LastBlockerId { get; private set; }
        public ICardInfo? LastBlockRole { get; private set; }


        private int exchangeReturnsLeft = 0;

        public bool IsExchanging
        {
            get { return Phase == GamePhase.AwaitingExchange; }
        }

        public string? ExchangePlayerId
        {
            get
            {
                if (IsExchanging)
                {
                    return table.ExchangeActorId;
                }
                return null;
            }
        }

        public bool IsWaitingForResponses
        {
            get
            {
                return Phase == GamePhase.AwaitingResponses ||
                       Phase == GamePhase.AwaitingBlockResponse;
            }
        }

        public bool AllPlayersResponded
        {
            get
            {
                lock (_lock)
                {
                    return (Phase == GamePhase.AwaitingResponses ||
                            Phase == GamePhase.AwaitingBlockResponse) &&
                           window.WaitingPlayers.Count == window.PlayerResponses.Count;
                }
            }
        }

        public List<string> GetWaitingPlayers()
        {
            lock (_lock)
            {
                return window.WaitingPlayers.ToList();
            }
        }

        public Dictionary<string, string> GetPlayerResponses()
        {
            lock (_lock)
            {
                return new Dictionary<string, string>(window.PlayerResponses);
            }
        }

        public bool IsGameOver
        {
            get { return Phase == GamePhase.GameOver; }
        }

        public string CurrentPlayerId
        {
            get
            {
                lock (_lock)
                {
                    return table.Players[currentIndex].PlayerId;
                }
            }
        }

        public GameEngine(List<string> playerIds, Random? random = null)
        {
            if (playerIds.Count < 2 || playerIds.Count > 4)
            {
                throw new ArgumentException("Игроков должно быть от 2 до 4.");
            }

            if (random != null)
            {
                this.random = random;
            }

            CreateDeck();

            foreach (string id in playerIds)
            {
                CoupPlayerState player = new CoupPlayerState { PlayerId = id };
                player.Cards.Add(TakeCard());
                player.Cards.Add(TakeCard());
                table.Players.Add(player);
            }
        }

        public List<CoupPlayerState> GetPlayers()
        {
            lock (_lock)
            {
                return table.Players.ToList();
            }
        }





        public GameResult HandleAction(string playerId, string? actionId, string? targetId)
        {
            IActionInfo? action = GameActions.Get(actionId);

            if (action == null)
            {
                return new GameResult
                {
                    Error = "Неизвестное действие."
                };
            }

            string? error;

            if (action.RequiresResponseWindow)
            {
                error = StartResponseWindow(playerId, action, targetId);
            }
            else
            {
                error = DoAction(playerId, action, targetId);
            }

            return new GameResult
            {
                Error = error,
                ActionId = action.Id,
                PlayerId = playerId,
                TargetId = targetId,
                WaitingForResponses = action.RequiresResponseWindow && error == null
            };
        }

        public string? ChooseCard(string playerId, int cardIndex)
        {
            lock (_lock)
            {
                if (Phase == GamePhase.AwaitingExchange)
                    return ReturnCard(playerId, cardIndex);

                return ChooseCardToLose(playerId, cardIndex);
            }
        }


        public string? DoAction(
            string playerId,
            IActionInfo action,
            string? targetId = null)
        {
            lock (_lock)
            {
                if (Phase == GamePhase.GameOver)
                    return "Игра уже закончена.";

                if (Phase != GamePhase.AwaitingAction)
                    return "Сейчас не время для действия.";

                if (playerId != table.Players[currentIndex].PlayerId)
                    return "Сейчас не ваш ход.";

                CoupPlayerState player = table.Players[currentIndex];

                if (player.Coins >= 10 && action.Id != "Coup")
                    return "У вас 10 монет или больше: нужно сделать переворот.";

                if (player.Coins < action.Cost)
                {
                    if (action.Id == "Coup")
                        return "Не хватает монет: переворот стоит 7.";

                    if (action.Id == "Assassinate")
                        return "Не хватает монет: убийство стоит 3.";

                    return "Недостаточно монет.";
                }

                if (!action.RequiresTarget)
                    targetId = null;

                if (!action.CanExecute(table, playerId, targetId))
                    return "Неверная цель.";

                player.Coins -= action.Cost;
                action.Execute(table, playerId, targetId);
                ProcessLosses();

                return null;
            }
        }

        public string? ChooseCardToLose(string playerId, int cardIndex)
        {
            lock (_lock)
            {
                if (Phase != GamePhase.AwaitingCardLoss || PendingLoserId != playerId)
                {
                    return "Сейчас выбирать карту не нужно.";
                }

                CoupPlayerState? player = table.Find(playerId);
                if (player == null || cardIndex < 0 || cardIndex >= player.Cards.Count)
                {
                    return "Неверный номер карты.";
                }

                LoseCard(player, cardIndex);
                PendingLoserId = null;
                ProcessLosses();
                return null;
            }
        }

        public string? ReturnCard(string playerId, int cardIndex)
        {
            lock (_lock)
            {
                if (Phase != GamePhase.AwaitingExchange || table.ExchangeActorId != playerId)
                {
                    return "Сейчас выбирать карту не нужно.";
                }

                CoupPlayerState? player = table.Find(playerId);
                if (player == null || cardIndex < 0 || cardIndex >= player.Cards.Count)
                {
                    return "Неверный номер карты.";
                }

                ICardInfo card = player.Cards[cardIndex];
                player.Cards.RemoveAt(cardIndex);
                deck.Add(card);

                exchangeReturnsLeft--;

                if (exchangeReturnsLeft <= 0)
                {
                    table.ExchangeActorId = null;
                    EndTurn();
                }

                return null;
            }
        }




        public string? StartResponseWindow(string playerId, IActionInfo action, string? targetId = null)
        {
            lock (_lock)
            {
                if (Phase == GamePhase.GameOver) return "Игра уже закончена.";

                if (Phase != GamePhase.AwaitingAction)
                    return "Сейчас не время для действия.";

                if (playerId != table.Players[currentIndex].PlayerId)
                    return "Сейчас не ваш ход.";

                CoupPlayerState me = table.Players[currentIndex];

                if (me.Coins >= 10)
                    return "У вас 10 монет или больше: нужно сделать переворот.";

                if (action.RequiresTarget)
                {
                    CoupPlayerState? target = table.Find(targetId);
                    if (target == null || target == me) return "Неверная цель.";
                }
                else
                {
                    targetId = null;
                }

                if (action.Cost > 0)
                {
                    if (me.Coins < action.Cost) return "Не хватает монет: нужно " + action.Cost + ".";
                    me.Coins -= action.Cost;
                }

                window.ActorId = playerId;
                window.Action = action;
                window.TargetId = targetId;
                window.BlockerId = null;
                window.BlockRole = null;

                window.WaitingPlayers.Clear();
                window.PlayerResponses.Clear();
                window.BlockRoles.Clear();

                foreach (CoupPlayerState player in table.Players)
                {
                    if (player.IsAlive && player.PlayerId != playerId)
                    {
                        window.WaitingPlayers.Add(player.PlayerId);
                    }
                }

                Phase = GamePhase.AwaitingResponses;

                return null;
            }
        }

        public GameResult HandleResponse(string playerId, string? responseName, string? roleName)
        {
            if (responseName != Reaction.Pass &&
                responseName != Reaction.Challenge &&
                responseName != Reaction.Block)
            {
                return new GameResult
                {
                    Error = "Неизвестный ответ."
                };
            }

            string? error = SubmitResponse(playerId, responseName, roleName);

            return new GameResult
            {
                Error = error,
                PlayerId = playerId,
                Resolved = error == null
                    ? ResolveResponses()
                    : ResolveResult.NotReadyOrNotAlive
            };
        }

        public string? SubmitResponse(string playerId, string response, string? roleName = null)
        {
            lock (_lock)
            {
                if (PendingAction == null ||
                    (Phase != GamePhase.AwaitingResponses && Phase != GamePhase.AwaitingBlockResponse))
                    return "Сейчас окно ответов не открыто.";

                if (window.WaitingPlayers.Contains(playerId) == false)
                    return "Вы не можете ответить на это действие.";

                if (window.PlayerResponses.ContainsKey(playerId))
                    return "Вы уже ответили.";

                IActionInfo action = PendingAction;

                if (response == Reaction.Challenge)
                {
                    if (Phase == GamePhase.AwaitingResponses && action.CanBeChallenged == false)
                        return "Вы не можете ответить на это действие.";
                }
                else if (response == Reaction.Block)
                {
                    if (Phase == GamePhase.AwaitingBlockResponse)
                        return "Вы не можете ответить на это действие.";

                    ICardInfo? role = GetBlockRole(action, playerId, roleName);
                    if (role == null)
                        return "Вы не можете ответить на это действие.";

                    window.BlockRoles[playerId] = role;
                }
                else if (response != Reaction.Pass)
                {
                    return "Неизвестный ответ.";
                }

                window.PlayerResponses.Add(playerId, response);

                return null;
            }
        }




        public void ClearResponseWindow()
        {
            lock (_lock)
            {
                window = new ActionWindow();
            }
        }

        public bool NeedsResponseFrom(string playerId)
        {
            lock (_lock)
            {
                return (Phase == GamePhase.AwaitingResponses ||
                        Phase == GamePhase.AwaitingBlockResponse) &&
                       window.WaitingPlayers.Contains(playerId) &&
                       window.PlayerResponses.ContainsKey(playerId) == false;
            }
        }


        public ResolveResult ResolveResponses()
        {
            lock (_lock)
            {
                if (PendingActionPlayerId == null || PendingAction == null)
                    return ResolveResult.NotReadyOrNotAlive;

                CoupPlayerState? actor = table.Find(PendingActionPlayerId);

                if (actor == null)
                {
                    ClearResponseWindow();
                    return ResolveResult.NotReadyOrNotAlive;
                }

                IActionInfo action = PendingAction;
                string? targetId = PendingTargetId;

                LastActorId = actor.PlayerId;
                LastAction = action;
                LastTargetId = targetId;
                LastBlockerId = BlockerId;
                LastBlockRole = BlockRole;

                var response = window.PlayerResponses
                    .FirstOrDefault(x => x.Value != Reaction.Pass);

             
                if (response.Key == null)
                {
                    if (window.PlayerResponses.Count < window.WaitingPlayers.Count)
                        return ResolveResult.NotReadyOrNotAlive;

                    ReactorId = null;
                    bool wasBlockWindow = Phase == GamePhase.AwaitingBlockResponse;

                    ClearResponseWindow();

                    if (wasBlockWindow)
                    {
                        EndTurn();
                        return ResolveResult.ActionBlocked;
                    }

                    action.Execute(table, actor.PlayerId, targetId);
                    ProcessLosses();

                    return ResolveResult.ActionDone;
                }

                ReactorId = response.Key;
                CoupPlayerState? reactor = table.Find(response.Key);

                
                if (Phase == GamePhase.AwaitingBlockResponse)
                {
                    CoupPlayerState? blocker = table.Find(BlockerId);
                    ICardInfo blockRole = BlockRole ?? GameCards.Duke;

                    ClearResponseWindow();

                    if (blocker != null && blocker.Cards.Contains(blockRole))
                    {
                        ReplaceCard(blocker, blockRole);
                        table.LossQueue.Add(actor.PlayerId);

                        ProcessLosses();
                        return ResolveResult.BlockChallengeFailed;
                    }

                    if (blocker != null)
                        table.LossQueue.Add(blocker.PlayerId);

                    action.Execute(table, actor.PlayerId, targetId);
                    ProcessLosses();

                    return ResolveResult.BlockChallengeSucceeded;
                }

               
                if (response.Value == Reaction.Block)
                {
                    window.BlockerId = response.Key;
                    window.BlockRole = window.BlockRoles[response.Key];

                    LastBlockerId = response.Key;
                    LastBlockRole = window.BlockRole;

                    window.WaitingPlayers.Clear();
                    window.PlayerResponses.Clear();
                    window.BlockRoles.Clear();

                    window.WaitingPlayers.Add(actor.PlayerId);
                    Phase = GamePhase.AwaitingBlockResponse;

                    return ResolveResult.BlockWindowOpened;
                }

              
                ICardInfo? claim = actor.Cards.FirstOrDefault(card =>
                    card.Actions.Any(a => a.Id == action.Id));

                ClearResponseWindow();

                if (claim != null)
                {
                    ReplaceCard(actor, claim);

                    if (reactor != null)
                        table.LossQueue.Add(reactor.PlayerId);

                    action.Execute(table, actor.PlayerId, targetId);
                    ProcessLosses();

                    return ResolveResult.ChallengeFailed;
                }

                if (action.Id == "Assassinate")
                    actor.Coins += 3;

                table.LossQueue.Add(actor.PlayerId);
                ProcessLosses();

                return ResolveResult.ChallengeSucceeded;
            }
        }


        private ICardInfo? GetBlockRole(IActionInfo action, string playerId, string? roleName)
        {
            if (action.Id != "ForeignAid" && playerId != PendingTargetId)
                return null;

            foreach (ICardInfo card in GameCards.All)
            {
                foreach (IActionInfo blocked in card.Blocks)
                {
                    if (blocked.Id == action.Id)
                    {
                        if (roleName == null || card.Id == roleName)
                        {
                            return card;
                        }
                    }
                }
            }

            return null;
        }




        private void ReplaceCard(CoupPlayerState player, ICardInfo card)
        {
            player.Cards.Remove(card);
            deck.Add(card);
            player.Cards.Add(TakeCard());
        }

        private void ProcessLosses()
        {
            while (table.LossQueue.Count > 0)
            {
                string id = table.LossQueue[0];
                table.LossQueue.RemoveAt(0);

                CoupPlayerState? p = table.Find(id);
                if (p == null) continue;

                if (p.Cards.Count == 1)
                {
                    LoseCard(p, 0);
                    continue;
                }

                PendingLoserId = id;
                Phase = GamePhase.AwaitingCardLoss;
                return;
            }

            PendingLoserId = null;

            if (CheckWinner()) return;

            if (table.ExchangeActorId != null)
            {
                StartExchange();
                return;
            }

            EndTurn();
        }

        private void StartExchange()
        {
            CoupPlayerState? actor = table.Find(table.ExchangeActorId);
            if (actor == null)
            {
                table.ExchangeActorId = null;
                EndTurn();
                return;
            }

            actor.Cards.Add(TakeCard());
            actor.Cards.Add(TakeCard());

            exchangeReturnsLeft = 2;
            Phase = GamePhase.AwaitingExchange;
        }

        private void LoseCard(CoupPlayerState player, int cardIndex)
        {
            ICardInfo card = player.Cards[cardIndex];
            player.Cards.RemoveAt(cardIndex);
            player.LostCards.Add(card);
        }

        private void CreateDeck()
        {
            foreach (ICardInfo type in GameCards.All)
            {
                for (int i = 0; i < 3; i++)
                {
                    deck.Add(type);
                }
            }
        }

        private ICardInfo TakeCard()
        {
            int index = random.Next(deck.Count);
            ICardInfo card = deck[index];
            deck.RemoveAt(index);
            return card;
        }

        private bool CheckWinner()
        {
            int aliveCount = 0;
            string aliveId = "";

            foreach (CoupPlayerState p in table.Players)
            {
                if (p.IsAlive)
                {
                    aliveCount++;
                    aliveId = p.PlayerId;
                }
            }

            if (aliveCount == 1)
            {
                WinnerId = aliveId;
            }

            if (aliveCount <= 1)
            {
                Phase = GamePhase.GameOver;
            }

            return aliveCount <= 1;
        }

        private void EndTurn()
        {
            if (CheckWinner()) return;

            MoveToNextPlayer();
            while (table.Players[currentIndex].IsAlive == false)
            {
                MoveToNextPlayer();
            }

            Phase = GamePhase.AwaitingAction;
        }

        private void MoveToNextPlayer()
        {
            currentIndex++;
            if (currentIndex >= table.Players.Count)
            {
                currentIndex = 0;
            }
        }










        public void RemovePlayer(string playerId)
        {
            lock (_lock)
            {
                CoupPlayerState? leaving = table.Find(playerId);
                if (leaving == null) return;

                bool wasHisTurn = table.Players[currentIndex] == leaving;
                bool wasBlocker = Phase == GamePhase.AwaitingBlockResponse && BlockerId == playerId;

                window.WaitingPlayers.Remove(playerId);
                window.PlayerResponses.Remove(playerId);
                window.BlockRoles.Remove(playerId);

                while (leaving.Cards.Count > 0)
                {
                    LoseCard(leaving, 0);
                }

                if (wasHisTurn)
                {
                    ClearResponseWindow();
                    table.LossQueue.Clear();
                    PendingLoserId = null;
                    table.ExchangeActorId = null;
                    EndTurn();
                    return;
                }

                if (wasBlocker)
                {
                    ClearResponseWindow();
                    EndTurn();
                    return;
                }

                if (PendingLoserId == playerId)
                {
                    PendingLoserId = null;
                    ProcessLosses();
                    return;
                }

                CheckWinner();
            }
        }
    }
}
