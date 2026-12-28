using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Wv2Overlay.Ui
{
    public enum FirstRunStep { Splash, Home, Welcome, Name }

    /// <summary>The screens of a first start, over the whole KelVolt window. The name screen also comes by itself, for + Create.</summary>
    public partial class FirstRunView : UserControl
    {
        private const string Unnamed = "My overlay";
        private readonly DispatcherTimer _splash = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        private readonly bool _nameOnly;

        /// <param name="nameOnly">Only the name screen; Back leaves it instead of going to the welcome.</param>
        public FirstRunView(bool nameOnly = false)
        {
            InitializeComponent();
            _nameOnly = nameOnly;
            NoMoreLine.Visibility = NoMoreBox.Visibility = nameOnly ? Visibility.Visible : Visibility.Collapsed;
            _splash.Tick += (_, __) => { if (Step == FirstRunStep.Splash) Go(FirstRunStep.Home); };
            PreviewMouseLeftButtonDown += (_, e) => { if (Step == FirstRunStep.Splash) { e.Handled = true; Go(FirstRunStep.Home); } };
            Unloaded += (_, __) => _splash.Stop();
            Go(nameOnly ? FirstRunStep.Name : FirstRunStep.Splash);
        }

        public FirstRunStep Step { get; private set; }
        public TextBox NameBox => Box;

        public TimeSpan SplashTime
        {
            get => _splash.Interval;
            set => _splash.Interval = value;
        }

        /// <summary>The name screen is done.</summary>
        public event Action<string>? Named;

        public event Action? LoadWanted;
        public event Action? Skipped;

        /// <summary>Settings from another PC, in place of the welcome.</summary>
        public event Action? ImportWanted;

        /// <summary>Back on a name screen that came by itself.</summary>
        public event Action? Cancelled;

        public void Go(FirstRunStep step)
        {
            Step = step;
            _splash.Stop();
            foreach (var (of, screen) in new (FirstRunStep, FrameworkElement)[] { (FirstRunStep.Splash, SplashStep), (FirstRunStep.Home, HomeStep), (FirstRunStep.Welcome, WelcomeStep), (FirstRunStep.Name, NameStep) })
            {
                screen.Visibility = of == step ? Visibility.Visible : Visibility.Collapsed;
                if (of == step) Motion.GrowOpen(screen);
            }
            if (step == FirstRunStep.Splash) _splash.Start();
            if (step == FirstRunStep.Name) Dispatcher.BeginInvoke(new Action(() => Box.Focus()), DispatcherPriority.Input);
        }

        private void OnCreate(object sender, RoutedEventArgs e) => Go(FirstRunStep.Welcome);
        private void OnLoad(object sender, RoutedEventArgs e) => LoadWanted?.Invoke();
        private void OnImport(object sender, RoutedEventArgs e) => ImportWanted?.Invoke();
        private void OnSkip(object sender, RoutedEventArgs e) => Skipped?.Invoke();
        private void OnWelcomeNext(object sender, RoutedEventArgs e) => Go(FirstRunStep.Name);

        private void OnBack(object sender, RoutedEventArgs e)
        {
            if (_nameOnly) Cancelled?.Invoke();
            else Go(FirstRunStep.Welcome);
        }

        private void OnNameNext(object sender, RoutedEventArgs e) => Named?.Invoke(Box.Text.Trim().Length == 0 ? Unnamed : Box.Text.Trim());

        private void OnNameKey(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            OnNameNext(sender, e);
        }
    }
}
