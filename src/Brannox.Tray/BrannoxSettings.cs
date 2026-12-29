namespace Brannox.Tray;

public sealed record BrannoxSettings(
    string GeminiApiKey,
    string GeminiModel,
    string ClaudeExecutable,
    string ClaudeModel,
    string EdgeTtsExecutable,
    string Voice,
    string AutoHotkeyExecutable,
    string ChromeExecutable,
    string AgentDirectory,
    string LogDirectory)
{
    public static BrannoxSettings FromEnvironment()
    {
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        return new BrannoxSettings(
            GeminiApiKey: Read("GEMINI_API_KEY", string.Empty),
            GeminiModel: Read("BRANNOX_GEMINI_MODEL", "gemini-2.5-flash"),
            ClaudeExecutable: Read("BRANNOX_CLAUDE", Path.Combine(roaming, "npm", "node_modules", "@anthropic-ai", "claude-code", "bin", "claude.exe")),
            ClaudeModel: Read("BRANNOX_CLAUDE_MODEL", "haiku"),
            EdgeTtsExecutable: Read("BRANNOX_EDGE_TTS", "edge-tts"),
            Voice: Read("BRANNOX_VOICE", "en-GB-RyanNeural"),
            AutoHotkeyExecutable: Read("BRANNOX_AUTOHOTKEY", Path.Combine(local, "Programs", "AutoHotkey", "v2", "AutoHotkey64.exe")),
            ChromeExecutable: Read("BRANNOX_CHROME", Path.Combine(programs, "Google", "Chrome", "Application", "chrome.exe")),
            AgentDirectory: Path.GetFullPath(Read("BRANNOX_AGENT_DIR", Path.Combine(AppContext.BaseDirectory, "agent"))),
            LogDirectory: Path.GetFullPath(Read("BRANNOX_LOG_DIR", Path.Combine(local, "Brannox", "logs"))));
    }

    private static string Read(string name, string fallback)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }
}
