using Brannox.Core.Ports;

namespace Brannox.Core.Conversation;

public sealed class ConversationLoop(
    ISpeechInput speechInput,
    ISpeechToText speechToText,
    IAssistantBrain brain,
    IVoiceOutput voice,
    IStatusSink status)
{
    private const int MinimumWords = 2;

    public async Task RunAsync(CancellationToken cancellation)
    {
        await brain.StartAsync(cancellation);
        while (!cancellation.IsCancellationRequested)
        {
            try
            {
                await HandleOneTurnAsync(cancellation);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                break;
            }
            catch (Exception problem)
            {
                status.Report(AssistantStatus.Error, problem.Message);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellation);
            }
        }
        status.Report(AssistantStatus.Off);
    }

    private async Task HandleOneTurnAsync(CancellationToken cancellation)
    {
        status.Report(AssistantStatus.Listening);
        var audio = await speechInput.CaptureUtteranceAsync(cancellation);

        status.Report(AssistantStatus.Thinking);
        var request = (await speechToText.TranscribeAsync(audio, cancellation)).Trim();
        if (CountWords(request) < MinimumWords) return;

        var answer = await brain.AskAsync(request, cancellation);
        if (string.IsNullOrWhiteSpace(answer)) return;
        status.Report(AssistantStatus.Speaking, answer);
        try
        {
            await voice.SpeakAsync(answer, cancellation);
        }
        finally
        {
            speechInput.DiscardPending();
        }
    }

    private static int CountWords(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
}
