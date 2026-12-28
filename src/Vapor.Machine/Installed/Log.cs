using System.Globalization;
using System.Text;
using Vapor.Core.Safety;

namespace Vapor.Machine.Installed;

/// <summary>
/// One small text file for each run that changes something or hits a bug. Until then the lines are only remembered.
/// It holds no contents of files, and nothing leaves the computer.
/// </summary>
public sealed class Log(string folder, TimeProvider clock, Action<string>? also = null)
{
    private const int Kept = 20;
    private readonly List<string> _lines = [];

    /// <summary>The file, once there is one.</summary>
    public string? Path { get; private set; }

    public void Add(string line)
    {
        var safe = SafeText.Display(line);
        also?.Invoke(safe);
        var time = clock.GetLocalNow().ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);
        _lines.Add($"{time}  {safe}");
        if (Path is not null) Write([_lines[^1]]);
    }

    /// <summary>The full error, for whoever looks into a bug.</summary>
    public void Add(Exception error)
    {
        foreach (var line in error.ToString().ReplaceLineEndings("\n").Split('\n')) Add(line);
    }

    /// <summary>From here the run is worth a file. A log that can't be written never stops the work.</summary>
    public void Keep()
    {
        if (Path is not null) return;
        var name = clock.GetLocalNow().ToString("yyyyMMdd-HHmmss-fff", CultureInfo.InvariantCulture);
        Path = System.IO.Path.Combine(folder, $"{name}-{Environment.ProcessId}.txt");
        Write(_lines);
    }

    private void Write(IReadOnlyList<string> lines)
    {
        try
        {
            Directory.CreateDirectory(folder);
            var isNew = !File.Exists(Path);
            File.AppendAllLines(Path!, lines, new UTF8Encoding(false));
            if (!isNew) return;
            foreach (var old in Directory.GetFiles(folder, "*.txt").OrderDescending(StringComparer.Ordinal).Skip(Kept)) File.Delete(old);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
        }
    }
}
