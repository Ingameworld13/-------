namespace Ipatsu.Core.Audio;

/// <summary>
/// Синтез усіх звуків у коді (без файлів): удар кістки, дзвіночок, щипкові струни (Карплюс — Стронґ) для музики.
/// Усі буфери моно, 44,1 кГц, амплітуда в межах [-1; 1].
/// </summary>
public static class Synth
{
    public const int SampleRate = 44100;

    public static float[] Generate(Sfx sfx) => Normalize(sfx switch
    {
        Sfx.RoundStart => Shuffle(),
        Sfx.Draw => Clack(260, 0.10, 0.5, 1, 0.45f),
        Sfx.Discard => Discard(),
        Sfx.Call => Call(),
        Sfx.Kan => Kan(),
        Sfx.Riichi => Riichi(),
        Sfx.Win => Win(),
        Sfx.Lose => Lose(),
        Sfx.RoundDraw => RoundDraw(),
        _ => throw new ArgumentOutOfRangeException(nameof(sfx)),
    });

    // ---------- Ефекти ----------

    private static float[] Discard()
    {
        var buffer = Empty(0.25);
        Mix(buffer, Clack(170, 0.2, 0.9, 2, 0.8f), 0);
        Mix(buffer, Clack(95, 0.2, 0.2, 3, 0.45f), 0.004);
        return buffer;
    }

    private static float[] Call()
    {
        var buffer = Empty(0.9);
        Mix(buffer, Clack(190, 0.15, 0.8, 4, 0.6f), 0);
        Mix(buffer, Pluck(659.25, 0.7, 0.997f, 11), 0.06, 0.55f);
        Mix(buffer, Pluck(880.0, 0.8, 0.997f, 12), 0.17, 0.55f);
        return buffer;
    }

    private static float[] Kan()
    {
        var buffer = Empty(1.2);
        Mix(buffer, Clack(150, 0.2, 0.8, 5, 0.7f), 0);
        Mix(buffer, Pluck(329.63, 0.9, 0.998f, 13), 0.06, 0.5f);
        Mix(buffer, Pluck(440.0, 0.9, 0.998f, 14), 0.16, 0.5f);
        Mix(buffer, Pluck(659.25, 1.0, 0.998f, 15), 0.26, 0.5f);
        Mix(buffer, Bell(220, 1.0), 0.06, 0.25f);
        return buffer;
    }

    private static float[] Riichi()
    {
        var buffer = Empty(1.6);
        Mix(buffer, Clack(140, 0.22, 0.7, 6, 0.7f), 0);
        Mix(buffer, Bell(1046.5, 1.4), 0.08, 0.45f);
        Mix(buffer, Bell(1568.0, 1.2), 0.2, 0.25f);
        return buffer;
    }

    private static float[] Win()
    {
        var buffer = Empty(2.8);
        double[] notes = { 523.25, 587.33, 659.25, 783.99, 880.0, 1046.5 };
        for (var i = 0; i < notes.Length; i++)
        {
            Mix(buffer, Pluck(notes[i], 1.0, 0.998f, 20 + i), 0.11 * i, 0.5f);
        }

        Mix(buffer, Bell(1046.5, 2.0), 0.7, 0.4f);
        Mix(buffer, Bell(1318.5, 2.0), 0.72, 0.3f);
        return buffer;
    }

    private static float[] Lose()
    {
        var buffer = Empty(1.3);
        Mix(buffer, Pluck(293.66, 1.1, 0.9975f, 30), 0, 0.55f);
        Mix(buffer, Pluck(246.94, 1.2, 0.9975f, 31), 0.25, 0.55f);
        return buffer;
    }

    private static float[] RoundDraw()
    {
        var buffer = Empty(1.6);
        Mix(buffer, Pluck(392.0, 1.2, 0.998f, 32), 0, 0.5f);
        Mix(buffer, Pluck(293.66, 1.4, 0.998f, 33), 0.35, 0.5f);
        return buffer;
    }

    private static float[] Shuffle()
    {
        var buffer = Empty(0.7);
        var random = new Random(77);
        for (var i = 0; i < 16; i++)
        {
            var at = random.NextDouble() * 0.5;
            var pitch = 150 + (random.NextDouble() * 120);
            Mix(buffer, Clack(pitch, 0.08, 0.9, 100 + i, 0.22f), at);
        }

        return buffer;
    }

    // ---------- Інструменти ----------

    /// <summary>Короткий «стук» кістки: затухаюче тіло з основним тоном + відфільтрований шум.</summary>
    private static float[] Clack(double pitchHz, double seconds, double noise, int seed, float gain)
    {
        var buffer = Empty(seconds);
        var random = new Random(seed);
        var low = 0f;
        for (var i = 0; i < buffer.Length; i++)
        {
            var t = i / (double)SampleRate;
            var body = Math.Sin(2 * Math.PI * pitchHz * t) * Math.Exp(-55 * t);
            var white = (random.NextDouble() * 2) - 1;
            low += 0.35f * ((float)white - low);
            var hit = low * Math.Exp(-170 * t) * noise * 2.2;
            buffer[i] = (float)((body * 0.7) + hit) * gain;
        }

        return buffer;
    }

    /// <summary>Щипкова струна (Карплюс — Стронґ): схоже на кото.</summary>
    private static float[] Pluck(double frequency, double seconds, float damping, int seed)
    {
        var buffer = Empty(seconds);
        var length = Math.Max(2, (int)Math.Round(SampleRate / frequency));
        var ring = new float[length];
        var random = new Random(seed);
        for (var i = 0; i < length; i++)
        {
            ring[i] = (float)((random.NextDouble() * 2) - 1);
        }

        var index = 0;
        var fade = (int)(0.03 * SampleRate);
        for (var i = 0; i < buffer.Length; i++)
        {
            var next = (index + 1) % length;
            var sample = ring[index];
            ring[index] = damping * 0.5f * (ring[index] + ring[next]);
            index = next;
            var tail = buffer.Length - i;
            buffer[i] = tail < fade ? sample * (tail / (float)fade) : sample;
        }

        return buffer;
    }

    /// <summary>Дзвіночок: основний тон і кілька негармонійних обертонів.</summary>
    private static float[] Bell(double frequency, double seconds)
    {
        var buffer = Empty(seconds);
        for (var i = 0; i < buffer.Length; i++)
        {
            var t = i / (double)SampleRate;
            var attack = Math.Min(1.0, t / 0.003);
            var value =
                (Math.Sin(2 * Math.PI * frequency * t) * Math.Exp(-3.0 * t)) +
                (0.5 * Math.Sin(2 * Math.PI * frequency * 2.76 * t) * Math.Exp(-5.0 * t)) +
                (0.25 * Math.Sin(2 * Math.PI * frequency * 5.4 * t) * Math.Exp(-8.0 * t));
            buffer[i] = (float)(value * attack * 0.5);
        }

        return buffer;
    }

    // ---------- Музика ----------

    private static readonly int[] ScaleSemitones = { 0, 2, 3, 7, 8 }; // гірадзьосі: D E F A B♭

    /// <summary>
    /// Фонова музика, ~50 с, яку можна зациклити без шва: хвости нот загортаються на початок.
    /// Детермінована (однаковий результат щоразу).
    /// </summary>
    public static float[] Music()
    {
        const double bpm = 62;
        const int bars = 12;
        var beat = 60.0 / bpm;
        var total = bars * 4 * beat;
        var buffer = Empty(total);
        var random = new Random(2024);
        var position = 4;
        var seedCounter = 500;

        for (var bar = 0; bar < bars; bar++)
        {
            var barStart = bar * 4 * beat;
            var root = bar % 2 == 0 ? 146.83 : 110.0; // D3 / A2
            MixWrap(buffer, Pluck(root, 3.2, 0.9988f, seedCounter++), barStart, 0.32f);
            MixWrap(buffer, Pluck(root * 1.5, 3.0, 0.9988f, seedCounter++), barStart + (2 * beat), 0.2f);

            double[][] rhythms =
            {
                new[] { 0.0, 1.0, 2.0, 3.0 },
                new[] { 0.0, 1.5, 2.0, 3.0 },
                new[] { 0.0, 2.0, 3.0 },
                new[] { 0.0, 0.5, 1.0, 2.5 },
            };
            var pattern = rhythms[(bar % 4 == 3 || bar == bars - 1) ? 2 : random.Next(rhythms.Length)];

            foreach (var at in pattern)
            {
                var step = random.Next(-2, 3);
                if (step == 0)
                {
                    step = random.Next(2) == 0 ? 1 : -1;
                }

                position = Math.Clamp(position + step, 0, 9);
                var frequency = ScaleFrequency(position);
                MixWrap(buffer, Pluck(frequency, 2.6, 0.9985f, seedCounter++), barStart + (at * beat), 0.38f);
            }
        }

        // Фінальний тон — D, щоб цикл звучав завершено.
        MixWrap(buffer, Pluck(293.66, 4.0, 0.999f, seedCounter), (bars * 4 * beat) - (3 * beat), 0.35f);
        return Normalize(buffer, 0.8f);
    }

    private static double ScaleFrequency(int degree)
    {
        var octave = degree / ScaleSemitones.Length;
        var semitone = (octave * 12) + ScaleSemitones[degree % ScaleSemitones.Length];
        return 293.66 * Math.Pow(2, semitone / 12.0);
    }

    // ---------- Утиліти ----------

    private static float[] Empty(double seconds) => new float[(int)(seconds * SampleRate)];

    private static void Mix(float[] destination, float[] source, double atSeconds, float gain = 1f)
    {
        var start = (int)(atSeconds * SampleRate);
        for (var i = 0; i < source.Length && start + i < destination.Length; i++)
        {
            destination[start + i] += source[i] * gain;
        }
    }

    /// <summary>Як <see cref="Mix"/>, але хвіст, що виходить за кінець, продовжується з початку буфера.</summary>
    private static void MixWrap(float[] destination, float[] source, double atSeconds, float gain)
    {
        var start = (int)(atSeconds * SampleRate);
        for (var i = 0; i < source.Length; i++)
        {
            destination[(start + i) % destination.Length] += source[i] * gain;
        }
    }

    private static float[] Normalize(float[] buffer, float peak = 0.9f)
    {
        var max = 0f;
        foreach (var sample in buffer)
        {
            max = Math.Max(max, Math.Abs(sample));
        }

        if (max > peak || (max > 0 && peak < 0.85f))
        {
            var scale = peak / max;
            for (var i = 0; i < buffer.Length; i++)
            {
                buffer[i] *= scale;
            }
        }

        return buffer;
    }
}
