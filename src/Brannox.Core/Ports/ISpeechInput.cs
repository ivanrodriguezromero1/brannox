namespace Brannox.Core.Ports;

public interface ISpeechInput
{
    Task<byte[]> CaptureUtteranceAsync(CancellationToken cancellation);

    void DiscardPending();
}
