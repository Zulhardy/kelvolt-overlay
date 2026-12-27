using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace Wv2Overlay.Ui
{
    /// <summary>A moving picture of how an overlay is moved. With Windows animations off it stands still, with the bar showing.</summary>
    public partial class MoveLesson : UserControl
    {
        public MoveLesson()
        {
            InitializeComponent();
            Loaded += (_, __) =>
            {
                if (Plays || !Motion.On) return;
                Plays = true;
                ((Storyboard)Resources["Play"]).Begin(this, isControllable: true);
            };
        }

        public bool Plays { get; private set; }

        public FrameworkElement Bar => TheBar;

        public string Words => $"{First.Text} {Second.Text} {Third.Text}";

        /// <summary>Stops the clock of the animation, which would run on unseen.</summary>
        public void Stop()
        {
            if (!Plays) return;
            ((Storyboard)Resources["Play"]).Stop(this);
            Plays = false;
        }
    }
}
