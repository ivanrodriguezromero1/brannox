using System.Net.Http.Json;
using System.Text.Json;
using Brannox.Core.Ports;

namespace Brannox.Infrastructure.Speech;

public sealed class GeminiSpeechToText(HttpClient http, string apiKey, string model) : ISpeechToText
{
    private const string Instruction = "Transcribe the English speech in this recording exactly as spoken, including any name at the start. Return only the transcript, with no quotes and no extra words. Never describe, guess or invent. If there is no clear human voice, for example only typing, clicks, breathing or background noise, return exactly NO_SPEECH.";
    private const string NoSpeechMarker = "NO_SPEECH";
    private const int MaxAttempts = 3;
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(12);

    public async Task<string> TranscribeAsync(byte[] waveAudio, CancellationToken cancellation)
    {
        var body = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { inline_data = new { mime_type = "audio/wav", data = Convert.ToBase64String(waveAudio) } },
                        new { text = Instruction },
                    },
                },
            },
            generationConfig = new { temperature = 0, thinkingConfig = new { thinkingBudget = 0 } },
        };
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        for (var attempt = 1; ; attempt++)
        {
            using var attemptCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            attemptCancellation.CancelAfter(AttemptTimeout);
            try
            {
                using var response = await http.PostAsJsonAsync(url, body, attemptCancellation.Token);
                response.EnsureSuccessStatusCode();
                using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(attemptCancellation.Token), cancellationToken: attemptCancellation.Token);
                return ReadText(document.RootElement);
            }
            catch (Exception) when (attempt < MaxAttempts && !cancellation.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt * attempt), cancellation);
            }
        }
    }

    private static string ReadText(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) || candidates.GetArrayLength() == 0) return string.Empty;
        if (!candidates[0].TryGetProperty("content", out var content) || !content.TryGetProperty("parts", out var parts)) return string.Empty;
        var transcript = string.Concat(parts.EnumerateArray().Select(part => part.TryGetProperty("text", out var text) ? text.GetString() : string.Empty));
        return transcript.Contains(NoSpeechMarker, StringComparison.Ordinal) ? string.Empty : transcript;
    }
}
