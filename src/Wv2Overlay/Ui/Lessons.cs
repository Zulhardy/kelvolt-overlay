using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    public enum Lesson { Lock, ChangeReading, AddReading }

    /// <summary>What the ring of a lesson goes around.</summary>
    public enum Mark { None, Padlock, Reading, ReadingLine, Done, SettingsButton, ReadingsButton, ReadingsList }

    /// <summary>What is on the screen at one moment, as far as a lesson cares. <paramref name="On"/> is the readings that are switched on.</summary>
    public sealed record LessonScene(bool Locked, bool BarShown, bool RightMenu, bool ReadingMenu, bool OverlayMenu, bool ReadingsList, IReadOnlyCollection<string> On);

    public static class Lessons
    {
        public static string Title(Lesson lesson) => lesson switch
        {
            Lesson.Lock => "Lock it for your game",
            Lesson.ChangeReading => "Change a reading",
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

        /// <summary>The step to say now and what to mark; empty once done.</summary>
        public (string Words, Mark Mark) Look(LessonScene now)
        {
            const string point = "Point at your overlay and keep the pointer still.";
            switch (Lesson)
            {
                case Lesson.Lock:
                    if (now.Locked) _seen = true;
                    else if (_seen) Done = true;
                    if (Done) break;
                    if (!now.BarShown) return (point, Mark.None);
                    return now.Locked ? ("It is locked: your clicks go to the game. Click the padlock again to unlock.", Mark.Padlock)
                        : ("Click the padlock in the title bar.", Mark.Padlock);
                case Lesson.ChangeReading:
                    if (now.ReadingMenu) _seen = true;
                    else if (_seen) Done = true;
                    if (Done) break;
                    if (now.ReadingMenu) return ("Its look, see-through and alarm are here. Click Done.", Mark.Done);
                    return now.RightMenu ? ("Choose the first line.", Mark.ReadingLine) : ("Right-click a reading on your overlay.", Mark.Reading);
                default:
                    if (_on != null && now.On.Any(id => !_on.Contains(id))) Done = true;
                    _on = new HashSet<string>(now.On);
                    if (Done) break;
                    if (now.ReadingsList) return ("Switch a reading on.", Mark.ReadingsList);
                    if (now.OverlayMenu) return ("Click Readings.", Mark.ReadingsButton);
                    return now.BarShown ? ("Click the settings button beside your overlay.", Mark.SettingsButton) : (point, Mark.None);
            }
            return ("", Mark.None);
        }
    }
}
