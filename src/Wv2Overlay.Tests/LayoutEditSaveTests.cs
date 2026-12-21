using System.Linq;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class LayoutEditSaveTests
    {
        private static CustomLayoutViewModel Editing()
        {
            var c = new OverlayViewModel().Custom;
            c.BeginEdit();
            return c;
        }

        private static string[] StoredIds(CustomLayoutViewModel c)
        {
            var (layouts, active) = c.ToLibrary();
            return layouts[active].Layout.Items.Select(i => i.Id).ToArray();
        }

        [Fact]
        public void Edits_are_shown_but_not_stored_until_saved()
        {
            var c = Editing();
            Assert.False(c.HasUnsavedChanges);
            c.SetEnabled("onboardIn", true);
            Assert.True(c.HasUnsavedChanges);
            Assert.True(c.IsEnabled("onboardIn"));
            Assert.DoesNotContain("onboardIn", StoredIds(c));
            int changed = 0; c.Changed += () => changed++;
            c.Save();
            Assert.False(c.HasUnsavedChanges);
            Assert.Contains("onboardIn", StoredIds(c));
            Assert.Equal(1, changed);                       // the app writes the file on Changed
        }

        [Fact]
        public void Discard_puts_the_saved_layout_back()
        {
            var c = Editing();
            c.SetEnabled("onboardIn", true);
            c.Rename("Other");
            c.External1Name = "Cable";
            c.Discard();
            Assert.False(c.HasUnsavedChanges);
            Assert.False(c.IsEnabled("onboardIn"));
            Assert.Equal("Custom 1", c.ActiveName);
            Assert.Equal("External 1", c.External1Name);
        }

        [Fact]
        public void Undoing_an_edit_by_hand_leaves_nothing_to_save()
        {
            var c = Editing();
            c.SetEnabled("onboardIn", true);
            c.SetEnabled("onboardIn", false);
            Assert.False(c.HasUnsavedChanges);
        }

        [Fact]
        public void Discarding_a_new_layout_removes_it_and_returns_to_the_previous_one()
        {
            var c = Editing();
            c.New();
            Assert.True(c.HasUnsavedChanges);
            Assert.Single(c.ToLibrary().Layouts);
            c.Discard();
            Assert.Equal(new[] { "Custom 1" }, c.LayoutNames);
            Assert.Equal(0, c.ActiveIndex);
        }

        [Fact]
        public void Switching_with_nothing_unsaved_is_stored_and_discard_stays_on_that_layout()
        {
            var c = new OverlayViewModel().Custom;
            c.New(); c.SwitchTo(0);
            c.BeginEdit();
            c.SwitchTo(1);
            Assert.False(c.HasUnsavedChanges);
            Assert.Equal(1, c.ToLibrary().Active);
            c.SetEnabled("onboardIn", true);
            c.Discard();
            Assert.Equal(1, c.ActiveIndex);
        }

        [Fact]
        public void Delete_takes_effect_at_once_and_drops_the_deleted_layouts_edits()
        {
            var c = new OverlayViewModel().Custom;
            c.New();
            c.BeginEdit();
            c.SetEnabled("onboardIn", true);
            Assert.True(c.DeleteActive());
            Assert.False(c.HasUnsavedChanges);
            Assert.Equal(new[] { "Custom 1" }, c.ToLibrary().Layouts.Select(l => l.Name).ToArray());
        }

        [Fact]
        public void Outside_the_editor_changes_are_stored_as_before()
        {
            var c = Editing();
            c.SetEnabled("onboardIn", true);
            c.EndEdit();                                    // leaving with unsaved changes drops them
            Assert.False(c.IsEnabled("onboardIn"));
            c.SetEnabled("onboardOut", true);
            Assert.Contains("onboardOut", StoredIds(c));
        }
    }
}
