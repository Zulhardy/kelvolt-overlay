using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    public enum Lesson { Lock, ChangeReading, AddReading }

    /// <summary>What the ring of a lesson goes around.</summary>
    public enum Mark { None, Overlay, Padlock, Reading, ReadingLine, ReadingMenu, SettingsButton, ReadingsButton, GroupArrows, OpenGroup }

    /// <summary>
    /// What is on the screen at one moment, as far as a lesson cares. <paramref name="BarShown"/> is the title bar, which shows while the overlay is pointed at.
    /// <paramref name="Alarm"/> is the heading of the alarm in the open reading menu, or null where the reading has none. <paramref name="Line"/> is what the first line of the open right-click menu says, or null;
    /// <paramref name="On"/> is the readings that are switched on.
    /// </summary>
    public sealed record LessonScene(bool Locked, bool BarShown, string? Line, string? Alarm, bool ReadingMenu, bool OverlayMenu, bool ReadingsList, bool GroupOpen, IReadOnlyCollection<string> On);

    public static class Lessons
    {
        public static string Title(Lesson lesson) => lesson switch
        {
            Lesson.Lock => "Lock it for your game",
            Lesson.ChangeReading => "Change how a reading looks",
            _ => "Add a reading",
        };
    }

    /// <summary>One lesson under way. It moves on only by what is seen to have happened, never by a click on the card.</summary>
    public sealed class LessonRun
    {
        private bool _seen;      // the padlock was seen shut, or the menu of a reading open
        private HashSet<string>? _on;

        public LessonRun(Lesson lesson) => Lesson = lesson;

        public Lesson Lesson { get; }
        public bool Done { get; private set; }

        /// <summary>The step to say now and what to mark; empty once done. The words are marked up for <see cref="InlineText"/>.</summary>
        public (string Words, Mark Mark) Look(LessonScene now)
        {
            const string point = "**Mouse over** the overlay and keep it still.";
            switch (Lesson)
            {
                case Lesson.Lock:
                    if (now.Locked) _seen = true;
                    else if (_seen) Done = true;
                    if (Done) break;
                    if (!now.BarShown) return (point, Mark.Overlay);
                    return now.Locked ? ("Overlay is locked in place. Click the **padlock** {i:locked} again to unlock.", Mark.Padlock)
                        : ("Click the **padlock** {i:padlock} in the title bar.", Mark.Padlock);
                case Lesson.ChangeReading:
                    if (now.ReadingMenu) _seen = true;
                    else if (_seen) Done = true;
                    if (Done) break;
                    if (now.ReadingMenu) return ((now.Alarm is { } alarm ? $"Its **Look**, **{alarm}** and **See-through** settings are here." : "Its **Look** and **See-through** settings are here.") + " Click **Done**.", Mark.ReadingMenu);
                    if (now.Line == null && !now.BarShown) return (point, Mark.Overlay);
                    return now.Line is { } line ? ($"Choose **{line}** at the top of the menu.", Mark.ReadingLine) : ("**Right-click** a reading on your overlay.", Mark.Reading);
                default:
                    if (_on != null && now.On.Any(id => !_on.Contains(id))) Done = true;
                    _on = new HashSet<string>(now.On);
                    if (Done) break;
                    if (now.ReadingsList) return now.GroupOpen ? ("**Switch a reading on.**", Mark.OpenGroup)
                        : ("The readings are in groups. Open one with its **arrow** {i:arrow}.", Mark.GroupArrows);
                    if (now.OverlayMenu) return ("Click **Readings**.", Mark.ReadingsButton);
                    return now.BarShown ? ("Click the **settings button** {i:settings} beside your overlay.", Mark.SettingsButton) : (point, Mark.Overlay);
            }
            return ("", Mark.None);
        }
    }
}
