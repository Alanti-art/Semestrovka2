using CoupGame.Services;
using CoupGame.Shared;
using CoupGame.Controls;
using System.Net.Sockets;
using System.Collections.ObjectModel;
using System.Text.Json;

namespace CoupGame
{
    public partial class MainPage : ContentPage
    {
        private readonly TcpChatClient _chatClient = new();

        public ObservableCollection<Player> Players { get; } = new();

        public ObservableCollection<PlayerView> GamePlayers { get; } = new();
        public ObservableCollection<string> Events { get; } = new();

        private string _myId = "";
        private List<string> _myCards = new List<string>();
        private bool _joined = false;
        private string _pendingAction = "";

        private int _lastCoins = -1;
        private int _lastCardCount = -1;
        private bool _lastWasExchanging = false;
        private bool _wasMyTurn = false;
        private bool _coinAnimationRunning = false;
        private bool _cardAnimationRunning = false;
        private bool _turnAnimationRunning = false;
        private Color? _coinsDefaultColor;
        private Color? _cardsDefaultColor;
        private Color? _turnDefaultColor;

        private readonly List<CardView> _handCards = new();

        private const double DesignWidth = 1100;
        private const double DesignHeight = 700;

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);
            FitToWindow(width, height);
        }

        private void FitToWindow(double width, double height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }

            double scale = Math.Min(1.0, Math.Min(width / DesignWidth, height / DesignHeight));
            if (scale <= 0)
            {
                return;
            }

           
            double virtualWidth = Math.Max(DesignWidth, width / scale);
            double virtualHeight = Math.Max(DesignHeight, height / scale);

            DesignSurface.WidthRequest = virtualWidth;
            DesignSurface.HeightRequest = virtualHeight;
            DesignSurface.Scale = scale;
            DesignSurface.TranslationX = (width - virtualWidth * scale) / 2.0;
            DesignSurface.TranslationY = (height - virtualHeight * scale) / 2.0;
        }

        private bool _rulesPinned;
        private bool _rulesButtonHovered;
        private bool _rulesPopupHovered;
        private CancellationTokenSource? _rulesHideCts;


        public MainPage()
        {
            InitializeComponent();
            PlayersCollectionView.ItemsSource = Players;
            BindableLayout.SetItemsSource(GamePlayersStack, GamePlayers);
            BindableLayout.SetItemsSource(EventsStack, Events);
            _coinsDefaultColor = MyCoinsLabel.TextColor;
            _cardsDefaultColor = MyCardsLabel.TextColor;
            _turnDefaultColor = TurnLabel.TextColor;
            BuildHandCards();
            _chatClient.MessageReceived += OnMessageReceived;
        }

        private async void ConnectButton_Clicked(object? sender, EventArgs e)
        {
            string userName = UserNameEntry.Text?.Trim() ?? string.Empty;
            string email = EmailEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(userName))
            {
                await DisplayAlert("Ошибка", "Введите имя пользователя.", "OK");
                return;
            }

            try
            {
                await _chatClient.ConnectAsync("127.0.0.1", 8888, userName, email);

                UserNameLabel.Text = userName;
                LoginLayout.IsVisible = false;
                ChatLayout.IsVisible = true;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка подключения", ex.Message, "OK");
            }
        }

        private async void DisconnectButton_Clicked(object? sender, EventArgs e)
        {
            _chatClient.Dispose();

            Players.Clear();
            GamePlayers.Clear();
            Events.Clear();
            _myId = "";
            _joined = false;
            _myCards.Clear();
            UpdateHandCards();
            GamePanel.IsVisible = false;
            LobbyPanel.IsVisible = true;

            _lastCoins = -1;
            _lastCardCount = -1;
            _lastWasExchanging = false;
            _wasMyTurn = false;

            _rulesPinned = false;
            _rulesButtonHovered = false;
            _rulesPopupHovered = false;
            _rulesHideCts?.Cancel();
            _rulesHideCts = null;
            RulesPopup.IsVisible = false;

            UserNameLabel.Text = string.Empty;
            UserNameEntry.Text = string.Empty;

            ChatLayout.IsVisible = false;
            LoginLayout.IsVisible = true;
        }

        private void RulesButton_PointerEntered(object? sender, PointerEventArgs e)
        {
            _rulesButtonHovered = true;
            ShowRules();
        }

        private void RulesButton_PointerExited(object? sender, PointerEventArgs e)
        {
            _rulesButtonHovered = false;
            ScheduleRulesHide();
        }

        private void RulesPopup_PointerEntered(object? sender, PointerEventArgs e)
        {
            _rulesPopupHovered = true;
            ShowRules();
        }

        private void RulesPopup_PointerExited(object? sender, PointerEventArgs e)
        {
            _rulesPopupHovered = false;
            ScheduleRulesHide();
        }

        private void RulesButton_Clicked(object? sender, EventArgs e)
        {
            _rulesPinned = !_rulesPinned;

            if (_rulesPinned || _rulesButtonHovered || _rulesPopupHovered)
            {
                ShowRules();
            }
            else
            {
                ScheduleRulesHide(0);
            }
        }

        private void ShowRules()
        {
            _rulesHideCts?.Cancel();
            _rulesHideCts = null;
            RulesPopup.IsVisible = true;
        }

        private void ScheduleRulesHide(int delayMs = 250)
        {
            if (_rulesPinned)
            {
                return;
            }

            _rulesHideCts?.Cancel();
            var cts = new CancellationTokenSource();
            _rulesHideCts = cts;
            _ = HideRulesAfterDelayAsync(cts.Token, delayMs);
        }

        private async Task HideRulesAfterDelayAsync(CancellationToken token, int delayMs)
        {
            try
            {
                await Task.Delay(delayMs, token);
            }
            catch (TaskCanceledException)
            {
                return;
            }

            if (token.IsCancellationRequested || _rulesPinned
                || _rulesButtonHovered || _rulesPopupHovered)
            {
                return;
            }

            RulesPopup.IsVisible = false;
            _rulesHideCts = null;
        }


        private void OnMessageReceived(string json)
        {
            GameMessage? message;

            try
            {
                message = JsonSerializer.Deserialize<GameMessage>(json);
            }
            catch (JsonException)
            {
                return;
            }

            if (message == null) return;

            MainThread.BeginInvokeOnMainThread(() => HandleMessage(message));
        }

        private async void HandleMessage(GameMessage message)
        {
            switch (message.Type)
            {
                case "Players":
                    _joined = true;

                    Players.Clear();
                    foreach (Player player in message.Players ?? [])
                    {
                        Players.Add(player);
                    }
                    break;

                case "GameState":
                    _joined = true;

                    if (message.PlayerViews == null)
                    {
                        Players.Clear();
                        foreach (Player player in message.Players ?? [])
                        {
                            Players.Add(player);
                        }
                    }
                    else
                    {
                        ShowGameState(message);
                    }
                    break;

                case "Event":
                    Events.Add(message.Text ?? "");
                    await EventsScroll.ScrollToAsync(EventsStack, ScrollToPosition.End, false);
                    break;

                case "GameOver":
                    Events.Add(message.Text ?? "Игра окончена");
                    await DisplayAlert("Игра окончена", message.Text ?? "", "OK");

                    Events.Clear();
                    GamePanel.IsVisible = false;
                    LobbyPanel.IsVisible = true;
                    break;

                case "Error":
                    await DisplayAlert("Ошибка", message.Error ?? "Что-то пошло не так.", "OK");

                    if (_joined == false)
                    {
                        DisconnectButton_Clicked(null, EventArgs.Empty);
                    }
                    break;
            }
        }


        private void ShowGameState(GameMessage message)
        {
            _myId = message.PlayerId ?? "";
            _pendingAction = message.Action ?? "";

            switch (message.Phase)
            {
                case "AwaitingAction":
                  
                    break;

                case "AwaitingResponses":
                   
                    break;

                case "AwaitingBlockResponse":
                   
                    break;

                case "AwaitingCardLoss":
                   
                    break;

                case "AwaitingExchange":
                   
                    break;

                case "GameOver":
                   
                    break;
            }

            System.Diagnostics.Debug.WriteLine(
                "Текущая фаза: " + message.Phase);

            LobbyPanel.IsVisible = false;
            GamePanel.IsVisible = true;

            GamePlayers.Clear();
            foreach (PlayerView view in message.PlayerViews ?? [])
            {
                GamePlayers.Add(view);
            }

            _myCards = message.MyCards ?? new List<string>();
            MyCardsLabel.Text = _myCards.Count == 0
                ? "Карт не осталось"
                : "Карт в руке: " + _myCards.Count;

            UpdateHandCards();

            string turnName = GetNameById(message.CurrentPlayerId);
            string actorName = GetNameById(message.ActionPlayerId);
            string targetName = GetNameById(message.TargetId);
            string blockerName = GetNameById(message.BlockerId);

            bool gameOver = message.WinnerId != null;
            bool myTurn = message.CurrentPlayerId == _myId;
            bool waitingCard = message.PendingLoserId != null;
            bool iChooseCard = message.PendingLoserId == _myId;
            bool exchanging = message.ExchangePlayerId != null;
            bool iExchange = message.ExchangePlayerId == _myId;
            bool windowOpen = message.ActionPlayerId != null;
            bool iMustRespond = message.NeedResponse;
            bool inBlockWindow = message.BlockerId != null;

            int myCoins = 0;
            foreach (PlayerView view in GamePlayers)
            {
                if (view.Id == _myId)
                {
                    myCoins = view.Coins;
                }
            }

            MyCoinsLabel.Text = "Монеты: " + myCoins;

            if (_lastCoins >= 0 && myCoins != _lastCoins)
            {
                _ = AnimateCoinsAsync(_lastCoins, myCoins);
            }

            bool exchangingNow = message.ExchangePlayerId != null;

            if (exchangingNow == false && _lastWasExchanging == false
                && _lastCardCount >= 0 && _myCards.Count < _lastCardCount)
            {
                _ = AnimateCardLossAsync();
            }

            _lastCoins = myCoins;
            _lastCardCount = _myCards.Count;
            _lastWasExchanging = exchangingNow;

            bool mustCoup = myCoins >= 10;

            IncomeButton.IsEnabled = mustCoup == false;
            ForeignAidButton.IsEnabled = mustCoup == false;
            TaxButton.IsEnabled = mustCoup == false;
            AssassinateButton.IsEnabled = mustCoup == false && myCoins >= 3;
            StealButton.IsEnabled = mustCoup == false;
            ExchangeButton.IsEnabled = mustCoup == false;
            CoupButton.IsEnabled = myCoins >= 7;




            ResponsePanel.IsVisible = iMustRespond && gameOver == false;
            



            if (iMustRespond)
            {
                ChallengeButton.Text = "Оспорить";
                ChallengeButton.IsVisible = true;
                BlockButton.IsVisible = false;
                PassButton.Text = "Пропустить";

                if (inBlockWindow)
                {
                    ResponseLabel.Text = blockerName + " блокирует (" +
                        GetRoleTitle(message.Role) +
                        "). Оспорить блокировку?";

                    ChallengeButton.Text = "Оспорить блокировку";
                    PassButton.Text = "Принять блокировку";
                }
                else
                {
                    switch (message.Action)
                    {
                        case "Tax":
                            ResponseLabel.Text = actorName +
                                " берёт налог (говорит, что он Герцог). Ваш ответ?";
                            break;

                        case "ForeignAid":
                            ResponseLabel.Text = actorName +
                                " берёт помощь. Ваш ответ?";

                            ChallengeButton.IsVisible = false;
                            BlockButton.IsVisible = true;
                            BlockButton.Text = "Заблокировать (Герцог)";
                            break;

                        case "Assassinate":
                            ResponseLabel.Text = actorName +
                                " хочет убить " + targetName +
                                " (говорит, что он Убийца). Ваш ответ?";

                            if (message.TargetId == _myId)
                            {
                                BlockButton.IsVisible = true;
                                BlockButton.Text = "Заблокировать (Контесса)";
                            }
                            break;

                        case "Steal":
                            ResponseLabel.Text = actorName +
                                " хочет украсть монеты у " + targetName +
                                " (говорит, что он Капитан). Ваш ответ?";

                            if (message.TargetId == _myId)
                            {
                                BlockButton.IsVisible = true;
                                BlockButton.Text =
                                    "Заблокировать (Капитан или Посол)";
                            }
                            break;

                        case "Exchange":
                            ResponseLabel.Text = actorName +
                                " меняет карты (говорит, что он Посол). Ваш ответ?";
                            break;
                    }
                }
            }

            if (gameOver)
            {
                TurnLabel.Text = "Игра окончена";
            }
            else if (waitingCard)
            {
                TurnLabel.Text = "Игрок выбирает карту для потери...";
            }
            else if (exchanging)
            {
                TurnLabel.Text = "Игрок меняет карты...";
            }
            else if (windowOpen)
            {
                TurnLabel.Text = "Ждём ответы игроков...";
            }
            else if (myTurn && mustCoup)
            {
                TurnLabel.Text =
                    "Ваш ход: у вас 10+ монет, нужно сделать переворот";
            }
            else if (myTurn)
            {
                TurnLabel.Text = "Ваш ход";
            }
            else
            {
                TurnLabel.Text = "Ходит: " + turnName;
            }

            if (myTurn && _wasMyTurn == false && gameOver == false)
            {
                _ = AnimateTurnAsync();
            }

            _wasMyTurn = myTurn;




            ActionButtonsPanel.IsEnabled =
                myTurn && waitingCard == false && exchanging == false
                && windowOpen == false && gameOver == false;





            bool chooseCard = (iChooseCard || iExchange) && gameOver == false;

            ChooseCardPanel.IsVisible = chooseCard;
            ChooseCardPanel.IsEnabled = chooseCard;

            if (chooseCard)
            {
                if (iExchange)
                {
                    ChooseCardLabel.Text =
                        "Обмен: какую карту вернуть в колоду?";
                }
                else
                {
                    ChooseCardLabel.Text = "Какую карту потерять?";
                }

                CardView[] cardViews =
                {
            Card0View,
            Card1View,
            Card2View,
            Card3View
        };

                for (int i = 0; i < cardViews.Length; i++)
                {
                    if (i < _myCards.Count)
                    {
                        cardViews[i].SetCard(_myCards[i]);
                    }
                    else
                    {
                        cardViews[i].IsVisible = false;
                    }
                }
            }
        }



        private void BuildHandCards()
        {
            for (int i = 0; i < 4; i++)
            {
                CardView view = new CardView
                {
                    WidthRequest = 72,
                    HeightRequest = 108,
                    IsInteractive = false,
                    IsVisible = false
                };

                _handCards.Add(view);
                MyCardsHost.Children.Add(view);
            }
        }

        private void UpdateHandCards()
        {
            for (int i = 0; i < _handCards.Count; i++)
            {
                if (i < _myCards.Count)
                {
                    _handCards[i].SetCard(_myCards[i]);
                }
                else
                {
                    _handCards[i].IsVisible = false;
                }
            }
        }

        private async Task AnimateCoinsAsync(int oldCoins, int newCoins)
        {
            if (_coinAnimationRunning)
            {
                return;
            }

            _coinAnimationRunning = true;
            try
            {
                bool gained = newCoins > oldCoins;
                MyCoinsLabel.TextColor = Color.FromArgb(gained ? "#2ECC71" : "#E74C3C");
                MyCoinsLabel.Text = (gained ? "+" : "") + (newCoins - oldCoins) + " → " + newCoins;

                await MyCoinsLabel.ScaleTo(1.35, 120, Easing.CubicOut);
                await MyCoinsLabel.ScaleTo(1.0, 180, Easing.CubicIn);

                int shownCoins = 0;
                foreach (PlayerView view in GamePlayers)
                {
                    if (view.Id == _myId)
                    {
                        shownCoins = view.Coins;
                    }
                }

                MyCoinsLabel.Text = "Монеты: " + shownCoins;
                MyCoinsLabel.TextColor = _coinsDefaultColor ?? Colors.Black;
            }
            finally
            {
                _coinAnimationRunning = false;
            }
        }

        private async Task AnimateCardLossAsync()
        {
            if (_cardAnimationRunning)
            {
                return;
            }

            _cardAnimationRunning = true;
            try
            {
                MyCardsLabel.TextColor = Color.FromArgb("#E74C3C");

                await MyCardsLabel.ScaleTo(1.2, 120, Easing.CubicOut);
                await MyCardsLabel.FadeTo(0.15, 150, Easing.CubicIn);
                await MyCardsLabel.FadeTo(1.0, 250, Easing.CubicOut);
                await MyCardsLabel.ScaleTo(1.0, 120, Easing.CubicIn);

                MyCardsLabel.TextColor = _cardsDefaultColor ?? Colors.Black;
            }
            finally
            {
                _cardAnimationRunning = false;
            }
        }

        private async Task AnimateTurnAsync()
        {
            if (_turnAnimationRunning)
            {
                return;
            }

            _turnAnimationRunning = true;
            try
            {
                TurnLabel.TextColor = Color.FromArgb("#2ECC71");

                await TurnLabel.ScaleTo(1.15, 150, Easing.CubicOut);
                await TurnLabel.ScaleTo(1.0, 200, Easing.CubicIn);

                TurnLabel.TextColor = _turnDefaultColor ?? Colors.Black;
            }
            finally
            {
                _turnAnimationRunning = false;
            }
        }

        private string GetNameById(string? playerId)
        {
            foreach (PlayerView view in GamePlayers)
            {
                if (view.Id == playerId)
                {
                    return view.Name;
                }
            }
            return "";
        }

        private string GetRoleTitle(string? role)
        {
            return CardCatalog.RussianName(role);
        }

        private async void StartGameButton_Clicked(object? sender, EventArgs e)
        {
            try
            {
                await _chatClient.SendStartGameAsync();
            }
            catch (Exception ex)
            {
                await ConnectionLostAsync(ex);
            }
        }

        private async void IncomeButton_Clicked(object? sender, EventArgs e)
        {
            await SendActionAsync("Income", null);
        }

        private async void ForeignAidButton_Clicked(object? sender, EventArgs e)
        {
            await SendActionAsync("ForeignAid", null);
        }

        private async void TaxButton_Clicked(object? sender, EventArgs e)
        {
            await SendActionAsync("Tax", null);
        }

        private async Task<PlayerView?> ChooseTargetAsync(string title)
        {
            List<PlayerView> targets = new List<PlayerView>();
            List<string> titles = new List<string>();

            foreach (PlayerView view in GamePlayers)
            {
                if (view.Id != _myId && view.IsAlive)
                {
                    targets.Add(view);
                    titles.Add(view.Name + " (монет: " + view.Coins + ", карт: " + view.CardsCount + ")");
                }
            }

            if (targets.Count == 0) return null;

            string choice = await DisplayActionSheet(title, "Отмена", null, titles.ToArray());

            if (choice == null || choice == "Отмена") return null;

            int index = titles.IndexOf(choice);
            if (index < 0) return null;

            return targets[index];
        }

        private async void CoupButton_Clicked(object? sender, EventArgs e)
        {
            PlayerView? target = await ChooseTargetAsync("Кого перевернуть?");
            if (target == null) return;

            await SendActionAsync("Coup", target.Id);
        }

        private async void AssassinateButton_Clicked(object? sender, EventArgs e)
        {
            PlayerView? target = await ChooseTargetAsync("Кого убить?");
            if (target == null) return;

            await SendActionAsync("Assassinate", target.Id);
        }

        private async void StealButton_Clicked(object? sender, EventArgs e)
        {
            PlayerView? target = await ChooseTargetAsync("У кого украсть монеты?");
            if (target == null) return;

            await SendActionAsync("Steal", target.Id);
        }

        private async void ExchangeButton_Clicked(object? sender, EventArgs e)
        {
            await SendActionAsync("Exchange", null);
        }

        private async void Card2Button_Clicked(object? sender, EventArgs e)
        {
            await SendChooseCardAsync(2);
        }

        private async void Card3Button_Clicked(object? sender, EventArgs e)
        {
            await SendChooseCardAsync(3);
        }

        private async void Card0Button_Clicked(object? sender, EventArgs e)
        {
            await SendChooseCardAsync(0);
        }

        private async void Card1Button_Clicked(object? sender, EventArgs e)
        {
            await SendChooseCardAsync(1);
        }

        private async void ChallengeButton_Clicked(object? sender, EventArgs e)
        {
            await SendReactionAsync("Challenge", null);
        }

        private async void BlockButton_Clicked(object? sender, EventArgs e)
        {
            string role = "Duke";

            if (_pendingAction == "Assassinate")
            {
                role = "Contessa";
            }

            if (_pendingAction == "Steal")
            {
                string choice = await DisplayActionSheet("Чем блокируете кражу?", "Отмена", null, "Капитан", "Посол");

                if (choice == "Капитан")
                {
                    role = "Captain";
                }
                else if (choice == "Посол")
                {
                    role = "Ambassador";
                }
                else
                {
                    return;
                }
            }

            await SendReactionAsync("Block", role);
        }

        private async void PassButton_Clicked(object? sender, EventArgs e)
        {
            await SendReactionAsync("Pass", null);
        }

        private async Task SendReactionAsync(string reaction, string? role)
        {
            ResponsePanel.IsVisible = false;

            try
            {
                await _chatClient.SendReactionAsync(reaction, role);
            }
            catch (Exception ex)
            {
                await ConnectionLostAsync(ex);
            }
        }

        private async Task SendActionAsync(string action, string? targetId)
        {
            try
            {
                await _chatClient.SendActionAsync(action, targetId);
            }
            catch (Exception ex)
            {
                await ConnectionLostAsync(ex);
            }
        }

        private async Task SendChooseCardAsync(int cardIndex)
        {
            ChooseCardPanel.IsVisible = false;
            ChooseCardPanel.IsEnabled = false;

            try
            {
                await _chatClient.SendChooseCardAsync(cardIndex);
            }
            catch (Exception ex)
            {
                await ConnectionLostAsync(ex);
            }
        }

        private async Task ConnectionLostAsync(Exception ex)
        {
            await DisplayAlert("Ошибка", $"Соединение с сервером потеряно: {ex.Message}", "OK");
            DisconnectButton_Clicked(null, EventArgs.Empty);
        }
    }
}