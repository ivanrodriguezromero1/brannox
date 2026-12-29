using Brannox.Core.Conversation;
using Brannox.Core.Listening;
using Brannox.Core.Ports;
using Brannox.Infrastructure.Audio;
using Brannox.Infrastructure.Brain;
using Brannox.Infrastructure.Logging;
using Brannox.Infrastructure.Speech;

namespace Brannox.Tray;

internal static class Program
{
    private const string AssistantName = "Brannox";
    private const string ExitArgument = "--exit";
    private const string ActionTools = "Bash(bash actions/run.sh *)";
    private static readonly Prosody AnswerProsody = new("+0%", "-2Hz", 1f);

    [STAThread]
    private static int Main(string[] arguments)
    {
        if (arguments.Contains(ExitArgument)) return SingleInstance.AskRunningInstanceToExit() ? 0 : 1;

        using var instance = SingleInstance.TryAcquire();
        if (instance is null) return 0;

        ApplicationConfiguration.Initialize();
        var settings = BrannoxSettings.FromEnvironment();
        var log = new JsonLinesActivityLog(settings.LogDirectory);
        using var http = new HttpClient();
        using var context = new BrannoxTrayContext((status, cancellation) => RunAssistantAsync(settings, http, log, status, cancellation));
        instance.OnExitRequested(context.RequestExit);
        log.Record("app_started");
        Application.Run(context);
        log.Record("app_stopped");
        return 0;
    }

    private static async Task RunAssistantAsync(BrannoxSettings settings, HttpClient http, IActivityLog log, IStatusSink status, CancellationToken cancellation)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(settings.GeminiApiKey)) throw new InvalidOperationException("GEMINI_API_KEY is not set");
            status.Report(AssistantStatus.Thinking);
            var voice = new EdgeTtsVoice(new EdgeTtsOptions(settings.EdgeTtsExecutable, settings.Voice, AnswerProsody), new Mp3Player());
            await using var brain = new ClaudeCodeBrain(BuildBrainOptions(settings), log);
            using var microphone = new MicrophoneUtteranceRecorder(new UtteranceDetectionOptions());
            var loop = new ConversationLoop(
                microphone,
                new GeminiSpeechToText(http, settings.GeminiApiKey, settings.GeminiModel),
                brain,
                voice,
                status,
                log,
                new WakePhrase(AssistantName));
            await loop.RunAsync(cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception problem)
        {
            log.Record("fatal_error", ("type", problem.GetType().Name), ("message", problem.Message));
            status.Report(AssistantStatus.Error);
        }
    }

    private static ClaudeCodeOptions BuildBrainOptions(BrannoxSettings settings) => new(
        Executable: settings.ClaudeExecutable,
        AgentDirectory: settings.AgentDirectory,
        Model: settings.ClaudeModel,
        SettingsFile: Path.Combine(settings.AgentDirectory, "brannox-settings.json"),
        InstructionsFile: Path.Combine(settings.AgentDirectory, "CLAUDE.md"),
        AllowedTools: ActionTools,
        Environment: new Dictionary<string, string>
        {
            ["BRANNOX_AUTOHOTKEY"] = settings.AutoHotkeyExecutable,
            ["BRANNOX_CHROME"] = settings.ChromeExecutable,
        });
}
