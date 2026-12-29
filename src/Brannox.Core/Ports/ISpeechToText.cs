namespace Brannox.Core.Ports;

public interface ISpeechToText
{
    Task<string> TranscribeAsync(byte[] waveAudio, CancellationToken cancellation);
}
