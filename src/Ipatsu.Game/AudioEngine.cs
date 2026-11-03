using Ipatsu.Core.Audio;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace Ipatsu.Game;

/// <summary>
/// Відтворення звуків і музики через NAudio: один мікшер, окремі канали для ефектів і музики, спільна гучність.
/// Якщо звукового пристрою немає, рушій тихо вимикається і гра триває без звуку.
/// </summary>
public sealed class AudioEngine : IDisposable
{
    private const float MusicGain = 0.25f;

    private readonly Dictionary<Sfx, float[]> _cache = new();
    private readonly object _lock = new();
    private readonly MixingSampleProvider? _mixer;
    private readonly VolumeSampleProvider? _master;
    private readonly WaveOutEvent? _output;
    private bool _disposed;
    private bool _musicRequested;
    private bool _musicStarted;

    public AudioEngine(int volume)
    {
        try
        {
            var format = WaveFormat.CreateIeeeFloatWaveFormat(Synth.SampleRate, 1);
            _mixer = new MixingSampleProvider(format) { ReadFully = true };
            _master = new VolumeSampleProvider(_mixer) { Volume = ToGain(volume) };
            _output = new WaveOutEvent { DesiredLatency = 100 };
            _output.Init(_master);
            _output.Play();
        }
        catch (Exception)
        {
            // Немає пристрою виведення, драйвер недоступний тощо: звук не критичний, гра має працювати без нього.
            _output?.Dispose();
            _output = null;
        }
    }

    public bool IsAvailable => _output is not null && !_disposed;

    /// <summary>Гучність 0..100 (як у налаштуваннях).</summary>
    public void SetVolume(int volume)
    {
        if (_master is not null)
        {
            _master.Volume = ToGain(volume);
        }
    }

    public void Play(Sfx sfx)
    {
        if (!IsAvailable)
        {
            return;
        }

        float[] samples;
        lock (_lock)
        {
            if (!_cache.TryGetValue(sfx, out samples!))
            {
                samples = Synth.Generate(sfx);
                _cache[sfx] = samples;
            }
        }

        _mixer!.AddMixerInput(new BufferProvider(samples, loop: false));
    }

    /// <summary>Запускає фонову музику по колу. Мелодія синтезується у фоновому потоці, щоб вікно не гальмувало.</summary>
    public void StartMusic()
    {
        if (!IsAvailable || _musicRequested)
        {
            return;
        }

        _musicRequested = true;
        Task.Run(() =>
        {
            var samples = Synth.Music();
            lock (_lock)
            {
                if (_disposed || _musicStarted)
                {
                    return;
                }

                _musicStarted = true;
                var music = new VolumeSampleProvider(new BufferProvider(samples, loop: true)) { Volume = MusicGain };
                _mixer!.AddMixerInput(music);
            }
        });
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
        }

        _output?.Stop();
        _output?.Dispose();
    }

    private static float ToGain(int volume) => (float)Math.Pow(Math.Clamp(volume, 0, 100) / 100.0, 1.5);

    private sealed class BufferProvider : ISampleProvider
    {
        private readonly float[] _samples;
        private readonly bool _loop;
        private int _position;

        public BufferProvider(float[] samples, bool loop)
        {
            _samples = samples;
            _loop = loop;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(Synth.SampleRate, 1);
        }

        public WaveFormat WaveFormat { get; }

        public int Read(float[] buffer, int offset, int count)
        {
            var written = 0;
            while (written < count)
            {
                if (_position >= _samples.Length)
                {
                    if (!_loop)
                    {
                        break;
                    }

                    _position = 0;
                }

                var chunk = Math.Min(count - written, _samples.Length - _position);
                Array.Copy(_samples, _position, buffer, offset + written, chunk);
                _position += chunk;
                written += chunk;
            }

            return written;
        }
    }
}
