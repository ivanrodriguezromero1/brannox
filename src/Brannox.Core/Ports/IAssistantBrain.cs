namespace Brannox.Core.Ports;

public interface IAssistantBrain : IAsyncDisposable
{
    Task StartAsync(CancellationToken cancellation);

    Task<string> AskAsync(string request, CancellationToken cancellation);
}
