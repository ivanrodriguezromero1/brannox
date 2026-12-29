using System.Text.Encodings.Web;
using System.Text.Json;
using Brannox.Core.Ports;

namespace Brannox.Infrastructure.Logging;

public sealed class JsonLinesActivityLog(string directory) : IActivityLog
{
    private const int DaysToKeep = 7;
    private const string FilePrefix = "brannox-";
    private static readonly JsonSerializerOptions Format = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly object _gate = new();
    private DateOnly _currentDay;

    public void Record(string activity, params (string Name, object? Value)[] details)
    {
        var now = DateTimeOffset.Now;
        var entry = new Dictionary<string, object?> { ["time"] = now.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz"), ["activity"] = activity };
        foreach (var (name, value) in details) entry[name] = value;

        lock (_gate)
        {
            try
            {
                var day = DateOnly.FromDateTime(now.DateTime);
                if (day != _currentDay) StartDay(day);
                File.AppendAllText(PathFor(day), JsonSerializer.Serialize(entry, Format) + Environment.NewLine);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
            }
        }
    }

    private void StartDay(DateOnly day)
    {
        Directory.CreateDirectory(directory);
        _currentDay = day;
        var oldestToKeep = PathFor(day.AddDays(1 - DaysToKeep));
        foreach (var file in Directory.GetFiles(directory, $"{FilePrefix}*.jsonl"))
        {
            if (string.CompareOrdinal(Path.GetFileName(file), Path.GetFileName(oldestToKeep)) < 0) File.Delete(file);
        }
    }

    private string PathFor(DateOnly day) => Path.Combine(directory, $"{FilePrefix}{day:yyyy-MM-dd}.jsonl");
}
