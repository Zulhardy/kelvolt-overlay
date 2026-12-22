using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wv2Overlay.Ui
{
    /// <summary>A header icon. It draws as a plain border, and screen readers and other assistive tools see it as a button they can press.</summary>
    public sealed class IconButton : Border
    {
        protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

        private sealed class Peer : FrameworkElementAutomationPeer, IInvokeProvider
        {
            public Peer(IconButton owner) : base(owner) { }

            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;
            protected override string GetClassNameCore() => nameof(IconButton);
            protected override System.Collections.Generic.List<AutomationPeer>? GetChildrenCore() => null;   // the glyph means nothing when read out
            protected override string GetHelpTextCore() => ((IconButton)Owner).ToolTip as string ?? "";      // says what the click does now
            public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.Invoke ? this : base.GetPattern(pattern);

            /// <summary>The same as a mouse click, which the header handles as the button goes down.</summary>
            public void Invoke() => Owner.Dispatcher.BeginInvoke(() =>
                Owner.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent }));
        }
    }
}
