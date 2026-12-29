namespace Brannox.Core.Listening;

public static class VoicePitch
{
    private const int LowestPitchHertz = 70;
    private const int HighestPitchHertz = 400;
    private const double MinimumPeriodicity = 0.6;

    public static bool IsPresent(ReadOnlySpan<byte> samples, int sampleRate)
    {
        var signal = Decode(samples);
        var shortestLag = sampleRate / HighestPitchHertz;
        var longestLag = Math.Min(sampleRate / LowestPitchHertz, signal.Length / 2);
        for (var lag = shortestLag; lag <= longestLag; lag++)
        {
            if (PeriodicityAt(signal, lag) >= MinimumPeriodicity) return CrossesZeroLikeVoice(signal, sampleRate);
        }
        return false;
    }

    private static double[] Decode(ReadOnlySpan<byte> samples)
    {
        var signal = new double[samples.Length / 2];
        double mean = 0;
        for (var index = 0; index < signal.Length; index++)
        {
            signal[index] = BitConverter.ToInt16(samples.Slice(index * 2, 2)) / 32768.0;
            mean += signal[index] / signal.Length;
        }
        for (var index = 0; index < signal.Length; index++) signal[index] -= mean;
        return signal;
    }

    private static double PeriodicityAt(double[] signal, int lag)
    {
        double product = 0;
        double energy = 0;
        double delayedEnergy = 0;
        for (var index = 0; index + lag < signal.Length; index++)
        {
            product += signal[index] * signal[index + lag];
            energy += signal[index] * signal[index];
            delayedEnergy += signal[index + lag] * signal[index + lag];
        }
        var scale = Math.Sqrt(energy * delayedEnergy);
        return scale > 0 ? product / scale : 0;
    }

    private static bool CrossesZeroLikeVoice(double[] signal, int sampleRate)
    {
        var crossings = 0;
        for (var index = 1; index < signal.Length; index++)
        {
            if (signal[index - 1] < 0 != signal[index] < 0) crossings++;
        }
        var crossingsPerSecond = crossings * (double)sampleRate / Math.Max(1, signal.Length);
        return crossingsPerSecond is >= 2 * LowestPitchHertz and <= 6000;
    }
}
