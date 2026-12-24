using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Wv2Overlay.Updates
{
    public enum NoteKind { Text, Heading, Bullet }

    /// <summary>One line of the release notes as plain text; Level is 1 for a bullet under a bullet.</summary>
    public sealed record NoteLine(NoteKind Kind, string Text, int Level = 0);

    /// <summary>Takes what changed out of a release page's text, and leaves out the marks it is written with.</summary>
    public static class ReleaseNotes
    {
        private const int MaxLength = 20000;   // many times a long release page

        /// <summary>
        /// From the heading that names the version, or else the first one about changes, up to the one about supporting the project. A page with no such
        /// heading is shown from its start.
        /// </summary>
        public static IReadOnlyList<NoteLine> WhatsNew(string body, string version)
        {
            var lines = Read(body.Length > MaxLength ? body.Substring(0, MaxLength) : body);
            int start = lines.FindIndex(l => l.Kind == NoteKind.Heading && Regex.IsMatch(l.Text, @"(?<![\d.])" + Regex.Escape(version) + @"(?!\.?\d)"));
            if (start < 0) start = lines.FindIndex(l => l.Kind == NoteKind.Heading && Regex.IsMatch(l.Text, @"^(What's new|New|Added|Changed|Fixed)\b", RegexOptions.IgnoreCase));
            if (start > 0) lines.RemoveRange(0, start);
            int end = lines.FindIndex(l => l.Kind == NoteKind.Heading && l.Text.StartsWith("Support the", StringComparison.OrdinalIgnoreCase));
            return end < 0 ? lines : lines.Take(end).ToList();
        }

        private static List<NoteLine> Read(string body)
        {
            var lines = new List<NoteLine>();
            bool open = false;   // the next plain line goes on with the last one
            foreach (var raw in Regex.Replace(body, "<!--.*?-->", "", RegexOptions.Singleline).Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) { open = false; continue; }
                var heading = Regex.Match(line, @"^#{1,6}\s+(.+?)\s*#*$");
                var bullet = Regex.Match(line, @"^[-*+]\s+(.+)$");
                if (heading.Success) { lines.Add(new NoteLine(NoteKind.Heading, Plain(heading.Groups[1].Value))); open = false; }
                else if (bullet.Success) { lines.Add(new NoteLine(NoteKind.Bullet, Plain(bullet.Groups[1].Value), raw.StartsWith("  ") || raw.StartsWith('\t') ? 1 : 0)); open = true; }
                else if (open && !Regex.IsMatch(line, @"^\d+\.\s")) lines[^1] = lines[^1] with { Text = lines[^1].Text + " " + Plain(line) };
                else { lines.Add(new NoteLine(NoteKind.Text, Plain(line))); open = true; }
            }
            return lines;
        }

        /// <summary>Links become their words; bold, italic and code lose their marks.</summary>
        private static string Plain(string text)
        {
            text = Regex.Replace(text, @"!?\[([^\[\]]*)\]\([^()\s]*\)", "$1");
            text = text.Replace("**", "").Replace("`", "");
            return Regex.Replace(text, @"(?<![\w*])\*(?![\s*])([^*]+)(?<!\s)\*(?![\w*])", "$1");
        }
    }
}
