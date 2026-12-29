using Brannox.Core.Conversation;
using Brannox.Core.Listening;
using Brannox.Core.Ports;
using Brannox.Infrastructure.Audio;
using Brannox.Infrastructure.Brain;
using Brannox.Infrastructure.Speech;

namespace Brannox.Tray;

internal static class Program
{
    private const string ActionTools = "Bash(bash actions/run.sh *)";
    private static readonly Prosody AnswerProsody = new("+0%", "-2Hz", 1f);

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var settings = BrannoxSettings.FromEnvironment();
        using var http = new HttpClient();
        Application.Run(new BrannoxTrayContext((status, cancellation) => RunAssistantAsync(settings, http, status, cancellation)));
    }

    private static async Task RunAssistantAsync(BrannoxSettings settings, HttpClient http, IStatusSink status, CancellationToken cancellation)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(settings.GeminiApiKey))
            {
                status.Report(AssistantStatus.Error, "GEMINI_API_KEY is not set");
                return;
            }
            status.Report(AssistantStatus.Thinking, "Starting");
            var voice = new EdgeTtsVoice(new EdgeTtsOptions(settings.EdgeTtsExecutable, settings.Voice, AnswerProsody), new Mp3Player());
            await using var brain = new ClaudeCodeBrain(BuildBrainOptions(settings));
            using var microphone = new MicrophoneUtteranceRecorder(new UtteranceDetectionOptions());
            var loop = new ConversationLoop(
                microphone,
                new GeminiSpeechToText(http, settings.GeminiApiKey, settings.GeminiModel),
                brain,
                voice,
                status);
            await loop.RunAsync(cancellation);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            status.Report(AssistantStatus.Off);
        }
        catch (Exception problem)
        {
            status.Report(AssistantStatus.Error, problem.Message);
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
