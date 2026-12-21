using System;
using System.Linq;
using System.Threading;
using Wv2Overlay.Settings;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class LayoutEditorGroupTests
    {
        private static void RunSta(Action action)
        {
            Exception? failure = null;
            var thread = new Thread(() => { try { action(); } catch (Exception ex) { failure = ex; } });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (failure != null) throw new Xunit.Sdk.XunitException(failure.ToString());
        }

        private static void With(Action<OverlayViewModel, LayoutEditorWindow> test) => RunSta(() =>
        {
            var vm = new OverlayViewModel();
            var editor = new LayoutEditorWindow(vm.Custom) { AskSave = _ => false };
            editor.Show();
            try { test(vm, editor); } finally { editor.Close(); }
        });

        private static readonly ComponentGroup[] Cards = { ComponentGroup.WvpPower, ComponentGroup.WvpTemps, ComponentGroup.GpuTemps, ComponentGroup.InfoLines };

        [Fact]
        public void Groups_show_counts_and_open_when_something_is_on() => With((vm, editor) =>
        {
            Assert.Equal(Cards, editor.GroupPanels.Keys);
            Assert.Equal(new[] { "4 of 4", "0 of 4", "2 of 5", "0 of 2" }, Cards.Select(editor.CountText));
            Assert.Equal(new[] { true, false, true, false }, Cards.Select(g => editor.GroupPanels[g].IsExpanded));
        });

        [Fact]
        public void Counts_follow_edits_without_opening_or_closing() => With((vm, editor) =>
        {
            vm.Custom.SetEnabled("onboardIn", true);
            Assert.Equal("1 of 4", editor.CountText(ComponentGroup.WvpTemps));
            Assert.False(editor.GroupPanels[ComponentGroup.WvpTemps].IsExpanded);
        });

        [Fact]
        public void Switching_saved_layouts_keeps_what_was_opened_or_closed() => With((vm, editor) =>
        {
            editor.GroupPanels[ComponentGroup.WvpPower].IsExpanded = false;
            editor.GroupPanels[ComponentGroup.InfoLines].IsExpanded = true;
            vm.Custom.New();
            vm.Custom.SwitchTo(0);
            Assert.False(editor.GroupPanels[ComponentGroup.WvpPower].IsExpanded);
            Assert.True(editor.GroupPanels[ComponentGroup.InfoLines].IsExpanded);
        });
    }
}
