using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace CoupGame.Controls
{
    public class CardView : ContentView
    {
        private readonly Image image;
        private readonly Border frame;
        private readonly Border imageFrame;
        private readonly Label caption;

        public event EventHandler? Clicked;

        public string? Card { get; private set; }

        public bool IsInteractive { get; set; } = true;

        public CardView()
        {
            frame = new Border
            {
                BackgroundColor = Color.FromArgb("#2D2B24"),
                Stroke = new SolidColorBrush(Color.FromArgb("#8C7436")),
                StrokeThickness = 1,
                Padding = new Thickness(3),
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(3) }
            };

            image = new Image
            {
                Aspect = Aspect.AspectFill,
                IsVisible = false
            };

            imageFrame = new Border
            {
                BackgroundColor = Color.FromArgb("#1B1A16"),
                Stroke = new SolidColorBrush(Color.FromArgb("#4B4638")),
                StrokeThickness = 1,
                Padding = 0,
                Content = image,
                StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(2) }
            };

            caption = new Label
            {
                FontFamily = "Georgia",
                FontSize = 11,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#3B3227"),
                BackgroundColor = Color.FromArgb("#E9DCBE"),
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                Padding = new Thickness(2, 2)
            };

            var inner = new Grid
            {
                RowDefinitions =
                {
                    new RowDefinition { Height = GridLength.Star },
                    new RowDefinition { Height = GridLength.Auto }
                },
                RowSpacing = 4
            };

            inner.Add(imageFrame, 0, 0);
            inner.Add(caption, 0, 1);

            frame.Content = inner;
            Content = frame;

            var tap = new TapGestureRecognizer();
            tap.Tapped += OnTapped;
            GestureRecognizers.Add(tap);
        }

        private void OnTapped(object? sender, TappedEventArgs e)
        {
            if (IsInteractive && IsVisible)
            {
                Clicked?.Invoke(this, EventArgs.Empty);
            }
        }

        public void SetCard(string? card)
        {
            Card = card;

            if (string.IsNullOrWhiteSpace(card))
            {
                IsVisible = false;
                return;
            }

            IsVisible = true;
            image.Source = ImageSource.FromFile(CardCatalog.ImageFile(card));
            image.IsVisible = true;
            caption.Text = CardCatalog.RussianName(card);
            //frame.Stroke = new SolidColorBrush(Color.FromArgb(CardCatalog.AccentColor(card)));
            SemanticProperties.SetDescription(this, CardCatalog.RussianName(card));
        }
    }
}
