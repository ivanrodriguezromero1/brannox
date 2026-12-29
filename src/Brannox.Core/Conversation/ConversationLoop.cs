using System.Diagnostics;
using Brannox.Core.Ports;

namespace Brannox.Core.Conversation;

public sealed class ConversationLoop(
    ISpeechInput speechInput,
    ISpeechToText speechToText,
    IAssistantBrain brain,
    IVoiceOutput voice,
    IStatusSink status,
    IActivityLog log,
    WakePhrase wakePhrase)
{
    private static readonly TimeSpan RequestAfterNameWindow = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PauseAfterError = TimeSpan.FromSeconds(2);
    private long? _calledAt;

    public async Task RunAsync(CancellationToken cancellation)
    {
        await brain.StartAsync(cancellation);
        log.Record("listening_started");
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
                log.Record("error", ("type", problem.GetType().Name), ("message", problem.Message));
                status.Report(AssistantStatus.Error);
                await Task.Delay(PauseAfterError, cancellation);
            }
        }
        log.Record("listening_stopped");
        status.Report(AssistantStatus.Off);
    }

    private async Task HandleOneTurnAsync(CancellationToken cancellation)
    {
        status.Report(AssistantStatus.Listening);
        var audio = await speechInput.CaptureUtteranceAsync(cancellation);
        var stage = Stopwatch.StartNew();
        var transcript = (await speechToText.TranscribeAsync(audio, cancellation)).Trim();
        var transcriptionMilliseconds = stage.ElapsedMilliseconds;

        var request = FindRequest(transcript);
        if (request is null)
        {
            log.Record("speech_ignored", ("transcriptionMs", transcriptionMilliseconds), ("characters", transcript.Length));
            return;
        }

        status.Report(AssistantStatus.Thinking);
        log.Record("request", ("text", request), ("transcriptionMs", transcriptionMilliseconds));
        stage.Restart();
        var answer = await brain.AskAsync(request, cancellation);
        log.Record("answer", ("text", answer), ("thinkingMs", stage.ElapsedMilliseconds));
        if (string.IsNullOrWhiteSpace(answer)) return;

        status.Report(AssistantStatus.Speaking);
        stage.Restart();
        try
        {
            await voice.SpeakAsync(answer, cancellation);
            log.Record("spoken", ("speakingMs", stage.ElapsedMilliseconds));
        }
        finally
        {
            speechInput.DiscardPending();
        }
    }

    private string? FindRequest(string transcript)
    {
        if (transcript.Length == 0) return null;
        var wasJustCalled = _calledAt is { } calledAt && Stopwatch.GetElapsedTime(calledAt) <= RequestAfterNameWindow;
        _calledAt = null;

        var wake = wakePhrase.Read(transcript);
        if (wake.Addressed && wake.Request.Length == 0)
        {
            _calledAt = Stopwatch.GetTimestamp();
            log.Record("called_by_name");
            return null;
        }
        return wake.Addressed || wasJustCalled ? wake.Request : null;
    }
}
