namespace Brannox.Core.Conversation;

public sealed class WakePhrase(string name)
{
    private const int MaxWordsInName = 3;
    private const int MaxDistance = 3;
    private static readonly string[] Greetings = ["hey", "hi", "hello", "ok", "okay"];
    private readonly string _name = Simplify(name);

    public WakeResult Read(string transcript)
    {
        var words = transcript.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var start = words.Length > 1 && Greetings.Contains(Simplify(words[0])) ? 1 : 0;
        for (var count = 1; count <= MaxWordsInName && start + count <= words.Length; count++)
        {
            var candidate = Simplify(string.Concat(words.Skip(start).Take(count)));
            if (!SoundsLikeName(candidate)) continue;
            var request = string.Join(' ', words.Skip(start + count)).Trim();
            return new WakeResult(true, request);
        }
        return new WakeResult(false, transcript.Trim());
    }

    private bool SoundsLikeName(string candidate) =>
        candidate.Length >= 4 && candidate[^1] == _name[^1] && candidate[^2] == _name[^2] && Distance(candidate, _name) <= MaxDistance;

    private static string Simplify(string text)
    {
        var letters = string.Concat(text.ToLowerInvariant().Where(char.IsAsciiLetter));
        return letters
            .Replace("cks", "x")
            .Replace("ks", "x")
            .Replace("ck", "x")
            .Replace("kn", "n")
            .Replace("ux", "ox")
            .Replace("ax", "ox");
    }

    private static int Distance(string left, string right)
    {
        var previous = Enumerable.Range(0, right.Length + 1).ToArray();
        for (var row = 1; row <= left.Length; row++)
        {
            var current = new int[right.Length + 1];
            current[0] = row;
            for (var column = 1; column <= right.Length; column++)
            {
                var substitution = previous[column - 1] + (left[row - 1] == right[column - 1] ? 0 : 1);
                current[column] = Math.Min(substitution, Math.Min(previous[column], current[column - 1]) + 1);
            }
            previous = current;
        }
        return previous[^1];
    }
}

public sealed record WakeResult(bool Addressed, string Request);
