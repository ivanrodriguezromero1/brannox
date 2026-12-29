using System.Diagnostics;
using Brannox.Core.Ports;
using Brannox.Infrastructure.Audio;

namespace Brannox.Infrastructure.Speech;

public sealed class EdgeTtsVoice(EdgeTtsOptions options, Mp3Player player) : IVoiceOutput
{
    private static readonly TimeSpan SynthesisTimeout = TimeSpan.FromSeconds(20);

    public async Task SpeakAsync(string text, CancellationToken cancellation)
    {
        var audio = await SynthesizeAsync(text, cancellation);
        await player.PlayAsync(audio, options.Prosody.Volume, cancellation);
    }

    private async Task<byte[]> SynthesizeAsync(string text, CancellationToken cancellation)
    {
        var start = new ProcessStartInfo(options.Executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
        };
        foreach (var argument in new[] { "--voice", options.Voice, $"--rate={options.Prosody.Rate}", $"--pitch={options.Prosody.Pitch}", "--text", text, "--write-media", "-" })
        {
            start.ArgumentList.Add(argument);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        timeout.CancelAfter(SynthesisTimeout);
        using var process = Process.Start(start) ?? throw new InvalidOperationException("edge-tts could not start");
        using var audio = new MemoryStream();
        var errors = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.StandardOutput.BaseStream.CopyToAsync(audio, timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw;
        }
        if (process.ExitCode != 0 || audio.Length == 0)
        {
            throw new InvalidOperationException($"edge-tts failed: {await errors}");
        }
        return audio.ToArray();
    }
}

public sealed record Prosody(string Rate, string Pitch, float Volume);

public sealed record EdgeTtsOptions(string Executable, string Voice, Prosody Prosody);
