using System.Threading.Channels;
using Brannox.Core.Listening;
using Brannox.Core.Ports;
using NAudio.Wave;

namespace Brannox.Infrastructure.Audio;

public sealed class MicrophoneUtteranceRecorder(UtteranceDetectionOptions options) : ISpeechInput, IDisposable
{
    private static readonly WaveFormat Format = new(16000, 16, 1);
    private readonly object _gate = new();
    private readonly UtteranceDetector _detector = new(options, Format.AverageBytesPerSecond);
    private Channel<byte[]> _utterances = Channel.CreateUnbounded<byte[]>();
    private WaveInEvent? _microphone;

    public async Task<byte[]> CaptureUtteranceAsync(CancellationToken cancellation)
    {
        EnsureRecording();
        return ToWave(await _utterances.Reader.ReadAsync(cancellation));
    }

    public void DiscardPending()
    {
        lock (_gate)
        {
            _detector.Reset();
            while (_utterances.Reader.TryRead(out _))
            {
            }
        }
    }

    public void Dispose() => Interlocked.Exchange(ref _microphone, null)?.Dispose();

    private void EnsureRecording()
    {
        if (_microphone is not null) return;
        DiscardPending();

        var utterances = Channel.CreateUnbounded<byte[]>();
        var microphone = new WaveInEvent { WaveFormat = Format, BufferMilliseconds = 50 };
        microphone.DataAvailable += (_, chunk) =>
        {
            lock (_gate)
            {
                var utterance = _detector.Accept(chunk.Buffer.AsSpan(0, chunk.BytesRecorded));
                if (utterance is not null) utterances.Writer.TryWrite(utterance);
            }
        };
        microphone.RecordingStopped += (_, stopped) =>
        {
            Interlocked.CompareExchange(ref _microphone, null, microphone);
            utterances.Writer.TryComplete(stopped.Exception ?? new InvalidOperationException("The microphone stopped"));
        };

        _utterances = utterances;
        _microphone = microphone;
        try
        {
            microphone.StartRecording();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private static byte[] ToWave(byte[] pcm)
    {
        using var output = new MemoryStream();
        using (var writer = new WaveFileWriter(output, Format))
        {
            writer.Write(pcm, 0, pcm.Length);
        }
        return output.ToArray();
    }
}
