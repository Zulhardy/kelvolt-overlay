using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>
    /// A check box whose Click also comes when a screen reader or voice control flips it. WPF's own check box only changes its tick then, so a setting that
    /// is saved on Click would not follow. Use this for every switch that listens to Click. Enter flips it as the space bar does; WPF would press the
    /// window's default button instead.
    /// </summary>
    public sealed class SwitchBox : CheckBox
    {
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                if (!e.IsRepeat) OnClick();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

        private sealed class Peer : CheckBoxAutomationPeer, IToggleProvider
        {
            public Peer(SwitchBox owner) : base(owner) { }

            void IToggleProvider.Toggle()
            {
                if (!IsEnabled()) throw new ElementNotEnabledException();
                ((SwitchBox)Owner).OnClick();       // flips the tick and raises Click, as the mouse and the space bar do
            }
        }
    }
}
