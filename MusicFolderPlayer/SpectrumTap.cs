using NAudio.Dsp;
using NAudio.Wave;

namespace MusicFolderPlayer;

// The output thread only hands off PCM. The visible display asks for the latest
// complete block, at its own rate, and never holds the lock while running an FFT.
public sealed class SpectrumTap(ISampleProvider source) : ISampleProvider
{
    const int Size = 1024;
    readonly object sync = new();
    readonly float[] samples = new float[Size], latest = new float[Size], snapshot = new float[Size];
    readonly Complex[] fft = new Complex[Size];
    static readonly float[] Window = Enumerable.Range(0, Size)
        .Select(i => (float)FastFourierTransform.HannWindow(i, Size)).ToArray();
    static readonly int[] Edges = Enumerable.Range(0, 33)
        .Select(i => (int)Math.Pow(Size / 2, i / 32d)).ToArray();
    int index;
    public volatile bool Enabled = true;
    public WaveFormat WaveFormat => source.WaveFormat;

    public int Read(float[] buffer, int offset, int count)
    {
        int read = source.Read(buffer, offset, count);
        if (!Enabled) { index = 0; return read; }
        int channels = WaveFormat.Channels;
        for (int i = offset; i < offset + read; i += channels)
        {
            float mono = 0;
            for (int c = 0; c < channels && i + c < offset + read; c++) mono += buffer[i + c];
            samples[index++] = mono / channels;
            if (index != Size) continue;
            lock (sync) samples.CopyTo(latest, 0);
            index = 0;
        }
        return read;
    }

    // Only the UI thread consumes frames. Passing an empty span skips that view.
    public void ReadFrame(Span<float> spectrum, Span<float> wave)
    {
        lock (sync) latest.CopyTo(snapshot, 0);
        for (int i = 0; i < wave.Length; i++) wave[i] = snapshot[i * 4];
        if (spectrum.IsEmpty) return;

        for (int i = 0; i < Size; i++)
        {
            fft[i].X = snapshot[i] * Window[i];
            fft[i].Y = 0;
        }
        FastFourierTransform.FFT(true, 10, fft);
        for (int b = 0; b < spectrum.Length; b++)
        {
            int lo = Edges[b], hi = Math.Min(Size / 2 - 1, Math.Max(lo + 1, Edges[b + 1]));
            float power = 0;
            for (int k = lo; k <= hi; k++)
                power = Math.Max(power, fft[k].X * fft[k].X + fft[k].Y * fft[k].Y);
            spectrum[b] = (float)Math.Clamp((10 * Math.Log10(Math.Max(power, 1e-10)) + 75) / 65, 0, 1);
        }
    }

    public (float[] Spectrum, float[] Wave) Snapshot()
    {
        float[] spectrum = new float[32], wave = new float[256];
        ReadFrame(spectrum, wave);
        return (spectrum, wave);
    }
}
