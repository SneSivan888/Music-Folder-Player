using NAudio.Dsp;
using NAudio.Wave;

namespace MusicFolderPlayer;

public sealed class EqualizerBand(int frequency, double initial, Action changed) : Observable
{
    public int Frequency => frequency;
    public string Label => frequency < 1000 ? frequency.ToString() : $"{frequency / 1000}K";
    double gain = initial;
    public double Gain
    {
        get => gain;
        set
        {
            if (!Set(ref gain, Math.Clamp(value, -12, 12))) return;
            changed();
        }
    }
}

public sealed class Equalizer
{
    public static IReadOnlyList<int> Frequencies { get; } = [60, 170, 310, 600, 1000, 3000, 6000, 12000, 14000, 16000];

    // Publish a complete snapshot. Only the audio thread touches filter history.
    sealed record Parameters(bool Enabled, float Preamp, float Balance, float[] Gains);
    volatile Parameters parameters = new(false, 1, 0, new float[Frequencies.Count]);

    public void Configure(Settings settings)
    {
        parameters = new(settings.EqualizerEnabled,
            (float)Math.Pow(10, settings.Preamp / 20), (float)settings.Balance,
            Array.ConvertAll(settings.EqualizerGains, value => (float)value));
    }

    public ISampleProvider Process(ISampleProvider source) => new Processor(source, this);

    sealed class Processor(ISampleProvider source, Equalizer owner) : ISampleProvider
    {
        public WaveFormat WaveFormat => source.WaveFormat;
        Parameters? applied;
        readonly BiQuadFilter?[][] filters = Enumerable.Range(0, source.WaveFormat.Channels)
            .Select(_ => new BiQuadFilter?[Frequencies.Count]).ToArray();

        void UpdateFilters(Parameters next)
        {
            int rate = WaveFormat.SampleRate;
            for (int band = 0; band < Frequencies.Count; band++)
            {
                if (applied?.Enabled == next.Enabled && applied.Gains[band] == next.Gains[band]) continue;
                int hz = Frequencies[band];
                foreach (var channel in filters)
                {
                    if (!next.Enabled || next.Gains[band] == 0 || hz >= rate * 0.49)
                        channel[band] = null;
                    else if (channel[band] is { } filter)
                        filter.SetPeakingEq(rate, hz, 1.4f, next.Gains[band]);
                    else
                        channel[band] = BiQuadFilter.PeakingEQ(rate, hz, 1.4f, next.Gains[band]);
                }
            }
            applied = next;
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int read = source.Read(buffer, offset, count);
            var p = owner.parameters;
            if (applied != p) UpdateFilters(p);
            if (!p.Enabled && p.Balance == 0) return read;
            for (int channel = 0; channel < filters.Length; channel++)
            {
                float gain = p.Enabled ? p.Preamp : 1;
                if (filters.Length == 2)
                    gain *= channel == 0 ? 1 - Math.Max(p.Balance, 0) : 1 + Math.Min(p.Balance, 0);
                for (int i = offset + channel; i < offset + read; i += filters.Length)
                {
                    float sample = buffer[i];
                    if (p.Enabled)
                        foreach (var filter in filters[channel])
                            if (filter != null) sample = filter.Transform(sample);
                    buffer[i] = Math.Clamp(sample * gain, -1, 1);
                }
            }
            return read;
        }
    }
}
