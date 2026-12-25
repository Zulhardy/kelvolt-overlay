using System;
using System.Buffers.Binary;
using System.Linq;
using System.Text;
using Wv2Overlay.Settings;

namespace Wv2Overlay.Sound
{
    /// <summary>Makes the sounds from sine waves, so there are no sound files to ship.</summary>
    public static class ChimeMaker
    {
        public const int Rate = 44100;

        /// <summary>How loud the sounds are at full volume, of 1. Critical is louder at every volume.</summary>
        public const double WarningPeak = 0.6, CriticalPeak = 0.9;

        private const double Tail = 1.2, FadeOut = 0.05, PauseBetween = 0.8;

        /// <summary>One of the tones a note is made of: its pitch as a multiple of the note's, how strong it is, and how fast it dies away, in seconds.</summary>
        private readonly record struct Tone(double Pitch, double Level, double Decay);

        private readonly record struct Note(double At, double Hertz);

        private sealed record Voice(double Attack, Tone[] Tones, Note[] Warning, Note[] Critical);

        private static readonly Voice Glass = new Voice(0.006, new[] { new Tone(1, 1, 0.45), new Tone(2, 0.25, 0.25), new Tone(3, 0.08, 0.12) },
            new[] { new Note(0, 659.3), new Note(0.16, 880) },
            new[] { new Note(0, 880), new Note(0.16, 659.3), new Note(0.5, 880), new Note(0.66, 659.3) });

        private static readonly Voice Wood = new Voice(0.002, new[] { new Tone(1, 1, 0.22), new Tone(3.93, 0.22, 0.06), new Tone(9.2, 0.05, 0.025) },
            new[] { new Note(0, 523.3), new Note(0.13, 784) },
            new[] { new Note(0, 784), new Note(0.13, 784), new Note(0.26, 523.3) });

        private static readonly Voice Soft = new Voice(0.03, new[] { new Tone(1, 1, 0.6), new Tone(2, 0.12, 0.4), new Tone(0.5, 0.25, 0.6) },
            new[] { new Note(0, 440) },
            new[] { new Note(0, 554.4), new Note(0.28, 440) });

        /// <summary>The sound as a wave file; <see cref="Chime.Both"/> is Warning, a pause and then Critical.</summary>
        /// <param name="longest">In seconds: each level has faded out by then, so the next one does not cut it off with a click.</param>
        public static byte[] Wave(AlarmSound sound, Chime chime, int volume, double longest = double.PositiveInfinity)
        {
            var voice = sound switch
            {
                AlarmSound.GlassChime => Glass,
                AlarmSound.WoodenTap => Wood,
                AlarmSound.SoftPulse => Soft,
                _ => throw new ArgumentOutOfRangeException(nameof(sound)),
            };
            double loud = volume / 100.0;
            double[] Warning() => Play(voice, voice.Warning, WarningPeak * loud, longest);
            double[] Critical() => Play(voice, voice.Critical, CriticalPeak * loud, longest);
            return File(chime switch
            {
                Chime.Warning => Warning(),
                Chime.Critical => Critical(),
                _ => Warning().Concat(new double[(int)(PauseBetween * Rate)]).Concat(Critical()).ToArray(),
            });
        }

        private static double[] Play(Voice voice, Note[] notes, double peak, double longest)
        {
            var wave = new double[(int)(Math.Min(notes.Max(n => n.At) + Tail, longest) * Rate)];
            foreach (var note in notes)
                for (int i = (int)(note.At * Rate), from = i; i < wave.Length; i++)
                {
                    double t = (i - from) / (double)Rate, value = 0;
                    foreach (var tone in voice.Tones) value += tone.Level * Math.Exp(-t / tone.Decay) * Math.Sin(2 * Math.PI * note.Hertz * tone.Pitch * t);
                    wave[i] += value * Math.Min(1, t / voice.Attack);
                }
            int fade = (int)(FadeOut * Rate);
            for (int i = 0; i < fade; i++) wave[^(i + 1)] *= i / (double)fade;      // a cut-off tail clicks
            double scale = peak / wave.Max(Math.Abs);
            for (int i = 0; i < wave.Length; i++) wave[i] *= scale;
            return wave;
        }

        /// <summary>16 bits, one channel.</summary>
        private static byte[] File(double[] wave)
        {
            const int header = 44;
            var file = new byte[header + wave.Length * 2];
            void Text(int at, string s) => Encoding.ASCII.GetBytes(s, file.AsSpan(at));
            void Int(int at, int v) => BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(at), v);
            void Short(int at, short v) => BinaryPrimitives.WriteInt16LittleEndian(file.AsSpan(at), v);
            Text(0, "RIFF"); Int(4, file.Length - 8); Text(8, "WAVE");
            Text(12, "fmt "); Int(16, 16); Short(20, 1); Short(22, 1); Int(24, Rate); Int(28, Rate * 2); Short(32, 2); Short(34, 16);
            Text(36, "data"); Int(40, wave.Length * 2);
            for (int i = 0; i < wave.Length; i++) Short(header + i * 2, (short)(wave[i] * short.MaxValue));
            return file;
        }
    }
}
