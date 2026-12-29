namespace Brannox.Core.Ports;

public interface IVoiceOutput
{
    Task SpeakAsync(string text, CancellationToken cancellation);
}
