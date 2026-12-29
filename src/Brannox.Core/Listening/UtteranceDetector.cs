namespace Brannox.Core.Listening;

public sealed class UtteranceDetector(UtteranceDetectionOptions options, int bytesPerSecond)
{
    private readonly Queue<byte[]> _preRoll = new();
    private readonly MemoryStream _speech = new();
    private double _noiseFloor;
    private int _preRollMilliseconds;
    private int _silentMilliseconds;
    private int _voicedMilliseconds;
    private bool _speaking;

    public byte[]? Accept(ReadOnlySpan<byte> samples)
    {
        var chunkMilliseconds = ToMilliseconds(samples.Length);
        var level = RootMeanSquare(samples);
        var loud = level >= CurrentThreshold();

        if (!_speaking)
        {
            if (!loud)
            {
                _noiseFloor += (level - _noiseFloor) * options.NoiseAdaptation;
                KeepPreRoll(samples.ToArray(), chunkMilliseconds);
                return null;
            }
            BeginSpeech();
        }

        _speech.Write(samples);
        _voicedMilliseconds += loud && VoicePitch.IsPresent(samples, bytesPerSecond / 2) ? chunkMilliseconds : 0;
        _silentMilliseconds = loud ? 0 : _silentMilliseconds + chunkMilliseconds;

        var tooLong = ToMilliseconds(_speech.Length) >= options.MaxUtteranceMilliseconds;
        if (_silentMilliseconds < options.EndSilenceMilliseconds && !tooLong) return null;

        var utterance = _voicedMilliseconds >= options.MinVoicedMilliseconds ? _speech.ToArray() : null;
        Reset();
        return utterance;
    }

    public void Reset()
    {
        _speech.SetLength(0);
        _preRoll.Clear();
        _preRollMilliseconds = 0;
        _silentMilliseconds = 0;
        _voicedMilliseconds = 0;
        _speaking = false;
    }

    private double CurrentThreshold() =>
        Math.Clamp(_noiseFloor * options.NoiseMultiplier, options.MinSpeechThreshold, options.MaxSpeechThreshold);

    private void BeginSpeech()
    {
        _speaking = true;
        while (_preRoll.TryDequeue(out var chunk)) _speech.Write(chunk);
        _preRollMilliseconds = 0;
    }

    private void KeepPreRoll(byte[] chunk, int milliseconds)
    {
        _preRoll.Enqueue(chunk);
        _preRollMilliseconds += milliseconds;
        while (_preRollMilliseconds > options.PreRollMilliseconds && _preRoll.TryDequeue(out var oldest))
        {
            _preRollMilliseconds -= ToMilliseconds(oldest.Length);
        }
    }

    private int ToMilliseconds(long bytes) => (int)(bytes * 1000 / bytesPerSecond);

    private static double RootMeanSquare(ReadOnlySpan<byte> samples)
    {
        var count = samples.Length / 2;
        if (count == 0) return 0;
        double sum = 0;
        for (var index = 0; index < count; index++)
        {
            var sample = BitConverter.ToInt16(samples.Slice(index * 2, 2)) / 32768.0;
            sum += sample * sample;
        }
        return Math.Sqrt(sum / count);
    }
}
