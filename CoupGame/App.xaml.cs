namespace CoupGame
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell())
            {
                Width = 1100,
                Height = 700,
                // Поле масштабируется под окно, поэтому минимум можно держать низким:
                // на Full HD спокойно влезают 4 окна 2×2.
                MinimumWidth = 560,
                MinimumHeight = 360
            };
        }
    }
}