using System.Collections.Generic;
using System.Linq;

namespace Wv2Overlay.Ui
{
    public enum Lesson { Lock, ChangeReading, AddReading, SetAlarm }

    /// <summary>What the ring of a lesson goes around.</summary>
    public enum Mark { None, Overlay, Padlock, Reading, ReadingLine, ReadingMenu, SettingsButton, ReadingsButton, GroupArrows, OpenGroup, AlarmSwitch, AlarmLimits, Bell, AlertsOff }

    /// <summary>
    /// What is on the screen at one moment, as far as a lesson cares. <paramref name="BarShown"/> is the title bar, which shows while the overlay is pointed at.
    /// <paramref name="Alarm"/> is the heading of the alarm in the open reading menu, or null where the reading has none. <paramref name="Line"/> is what the first line of the open right-click menu says, or null;
    /// <paramref name="On"/> is the readings that are switched on.
    /// </summary>
    public sealed record LessonScene(bool Locked, bool BarShown, string? Line, string? Alarm, bool ReadingMenu, bool OverlayMenu, bool ReadingsList, bool GroupOpen, IReadOnlyCollection<string> On)
    {
        /// <summary>The alarm switch in the open reading menu, whether that reading has a limit to go off at, and whether on-screen alerts are on.</summary>
        public bool AlarmOn { get; init; }
        public bool Limit { get; init; }
        public bool Alerts { get; init; }
    }

    public static class Lessons
    {
        /// <summary>The three on the card; the others are only asked for in Help.</summary>
        public static readonly Lesson[] Starter = { Lesson.Lock, Lesson.ChangeReading, Lesson.AddReading };

        public static string Title(Lesson lesson) => lesson switch
        {
            Lesson.Lock => "Lock the overlay in place",
            Lesson.ChangeReading => "Change how a reading looks",
            Lesson.AddReading => "Add a reading",
            _ => "Set an alarm",
        };
    }

    /// <summary>One lesson under way. It moves on only by what is seen to have happened, never by a click on the card.</summary>
    public sealed class LessonRun
    {
        private bool _seen;      // the padlock was seen shut, or the menu of a reading open
        private HashSet<string>? _on;
        private bool _armed;      // an alarm was set and its menu closed
        private bool? _hadAlerts;

        /// <summary>The lesson itself had on-screen alerts switched on, so they are its to switch off.</summary>
        public bool TriedAlerts { get; private set; }

        public LessonRun(Lesson lesson) => Lesson = lesson;

        public Lesson Lesson { get; }
        public bool Done { get; private set; }

        private const string Point = "**Mouse over** the overlay and keep it still.";

        /// <summary>The way into the menu of a reading.</summary>
        private static (string, Mark) Choose(LessonScene now) =>
            now.Line is { } line ? ($"Choose **{line}** at the top of the menu.", Mark.ReadingLine)      // it was right-clicked
            : now.OverlayMenu ? ("**Click** a reading on your overlay.", Mark.Reading)
            : now.BarShown ? ("Click the **settings button** {i:settings} beside your overlay.", Mark.SettingsButton) : (Point, Mark.Overlay);

        /// <summary>The step to say now and what to mark; empty once done. The words are marked up for <see cref="InlineText"/>.</summary>
        public (string Words, Mark Mark) Look(LessonScene now)
        {
            switch (Lesson)
            {
                case Lesson.Lock:
                    if (now.Locked) _seen = true;
                    else if (_seen) Done = true;
                    if (Done) break;
                    if (!now.BarShown) return (Point, Mark.Overlay);
                    return now.Locked ? ("Overlay is locked in place. Click the **padlock** {i:locked} again to unlock.", Mark.Padlock)
                        : ("Click the **padlock** {i:padlock} in the title bar.", Mark.Padlock);
                case Lesson.ChangeReading:
                    if (now.ReadingMenu) _seen = true;
                    else if (_seen) Done = true;
                    if (Done) break;
                    if (now.ReadingMenu) return ((now.Alarm is { } alarm ? $"Its **Look**, **{alarm}** and **Opacity** settings are here." : "Its **Look** and **Opacity** settings are here.") + " Click **Done**.", Mark.ReadingMenu);
                    return Choose(now);
                case Lesson.SetAlarm:
                    _hadAlerts ??= now.Alerts;
                    if (!_armed)
                    {
                        if (now.ReadingMenu)
                        {
                            _seen = now.Alarm != null && now.AlarmOn && now.Limit;
                            if (now.Alarm is not { } name) return ("This reading has no alarm. Click **Done** and choose another.", Mark.ReadingMenu);
                            if (!now.AlarmOn) return ($"Under **{name}**, switch on **Alarm**.", Mark.AlarmSwitch);
                            return (now.Limit ? "It pulsates when it passes **Warning** or **Critical**. Change the values if you like, then click **Done**."
                                : "Switch on **Warning** or **Critical** and type where it starts.", Mark.AlarmLimits);
                        }
                        if (!_seen) return Choose(now);
                        _armed = true;
                    }
                    if (_hadAlerts == true) Done = true;      // they are on already: nothing to try
                    else if (now.Alerts)
                    {
                        TriedAlerts = true;
                        return ("The overlay is hidden until a reading needs you. Click the small **bell** {i:bell} in the corner to see it, then click the **bell** in the title bar to switch alerts off.", Mark.AlertsOff);
                    }
                    else if (TriedAlerts) Done = true;
                    else return now.BarShown ? ("Want the overlay only when something is wrong? Click the **bell** {i:bell} to switch on **On-screen alerts**.", Mark.Bell) : (Point, Mark.Overlay);
                    break;
                default:
                    if (_on != null && now.On.Any(id => !_on.Contains(id))) Done = true;
                    _on = new HashSet<string>(now.On);
                    if (Done) break;
                    if (now.ReadingsList) return now.GroupOpen ? ("**Switch a reading on.**", Mark.OpenGroup)
                        : ("The readings are in groups. Open one with its **arrow** {i:arrow}.", Mark.GroupArrows);
                    if (now.OverlayMenu) return ("Click **Readings**.", Mark.ReadingsButton);
                    return now.BarShown ? ("Click the **settings button** {i:settings} beside your overlay.", Mark.SettingsButton) : (Point, Mark.Overlay);
            }
            return ("", Mark.None);
        }
    }
}
