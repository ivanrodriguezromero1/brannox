using System.Diagnostics;
using System.Text.Json;
using Brannox.Core.Ports;

namespace Brannox.Infrastructure.Brain;

public sealed class ClaudeCodeBrain(ClaudeCodeOptions options, IActivityLog log) : IAssistantBrain
{
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(60);
    private readonly SemaphoreSlim _turn = new(1, 1);
    private Process? _process;
    private TaskCompletionSource<string>? _pendingAnswer;

    public Task StartAsync(CancellationToken cancellation)
    {
        EnsureRunning();
        return Task.CompletedTask;
    }

    public async Task<string> AskAsync(string request, CancellationToken cancellation)
    {
        await _turn.WaitAsync(cancellation);
        try
        {
            EnsureRunning();
            var answer = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pendingAnswer = answer;
            var message = JsonSerializer.Serialize(new { type = "user", message = new { role = "user", content = request } });
            await _process!.StandardInput.WriteLineAsync(message.AsMemory(), cancellation);
            await _process.StandardInput.FlushAsync(cancellation);
            return await answer.Task.WaitAsync(AnswerTimeout, cancellation);
        }
        finally
        {
            _pendingAnswer = null;
            _turn.Release();
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_process is { HasExited: false })
        {
            _process.StandardInput.Close();
            if (!_process.WaitForExit(3000)) _process.Kill(entireProcessTree: true);
        }
        _process?.Dispose();
        return ValueTask.CompletedTask;
    }

    private void EnsureRunning()
    {
        if (_process is { HasExited: false }) return;
        _process?.Dispose();

        var start = new ProcessStartInfo(options.Executable)
        {
            WorkingDirectory = options.AgentDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var argument in BuildArguments()) start.ArgumentList.Add(argument);
        foreach (var (name, value) in options.Environment) start.Environment[name] = value;

        var process = Process.Start(start) ?? throw new InvalidOperationException("Claude Code could not start");
        process.OutputDataReceived += (_, line) => HandleLine(line.Data);
        process.ErrorDataReceived += (_, _) => { };
        process.Exited += (_, _) => _pendingAnswer?.TrySetException(new InvalidOperationException("Claude Code stopped"));
        process.EnableRaisingEvents = true;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _process = process;
    }

    private IEnumerable<string> BuildArguments() =>
    [
        "-p",
        "--input-format", "stream-json",
        "--output-format", "stream-json",
        "--verbose",
        "--model", options.Model,
        "--effort", "low",
        "--settings", options.SettingsFile,
        "--setting-sources", "project",
        "--system-prompt-file", options.InstructionsFile,
        "--strict-mcp-config",
        "--disable-slash-commands",
        "--tools", "Bash",
        "--allowedTools", options.AllowedTools,
    ];

    private void HandleLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return;
        try
        {
            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (!root.TryGetProperty("type", out var type)) return;
            if (type.GetString() == "assistant") RecordActions(root);
            if (type.GetString() != "result") return;
            var isError = root.TryGetProperty("is_error", out var error) && error.GetBoolean();
            var text = root.TryGetProperty("result", out var result) ? result.GetString() ?? string.Empty : string.Empty;
            if (isError) _pendingAnswer?.TrySetException(new InvalidOperationException(text));
            else _pendingAnswer?.TrySetResult(text);
        }
        catch (JsonException)
        {
        }
    }

    private void RecordActions(JsonElement root)
    {
        if (!root.TryGetProperty("message", out var message) || !message.TryGetProperty("content", out var content)) return;
        if (content.ValueKind != JsonValueKind.Array) return;
        foreach (var block in content.EnumerateArray())
        {
            if (!block.TryGetProperty("type", out var type) || type.GetString() != "tool_use") continue;
            var command = block.TryGetProperty("input", out var input) && input.TryGetProperty("command", out var text) ? text.GetString() : null;
            log.Record("action", ("command", command));
        }
    }
}

public sealed record ClaudeCodeOptions(
    string Executable,
    string AgentDirectory,
    string Model,
    string SettingsFile,
    string InstructionsFile,
    string AllowedTools,
    IReadOnlyDictionary<string, string> Environment);
