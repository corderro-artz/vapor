using System.Diagnostics;
using Spectre.Console;
using Vapor.Machine.Kinds;

namespace Vapor.Cli.Screen;

/// <summary>Four lines, one for each stage. In a log file each is written once, when its stage ends.</summary>
internal sealed class ProgressScreen(IAnsiConsole console, bool moving) : IProgress<StageProgress>, IDisposable
{
    private const int BarLength = 24;
    private static readonly TimeSpan s_pause = TimeSpan.FromMilliseconds(100);
    private static readonly Stage[] s_stages = [Stage.Download, Stage.Check, Stage.Unpack, Stage.Finish];

    private readonly Lines _lines = new(console);
    private readonly long[] _bytes = new long[s_stages.Length];
    private StageProgress _now;
    private long _drawn;
    private bool _isDrawn;

    public void Report(StageProgress value)
    {
        // The check begins by itself, once every byte is here.
        if (value.Stage == Stage.Download && value.Done == value.Total) value = new(Stage.Check);
        var before = _now;
        _now = value;
        if (before.Stage == Stage.Download && before.Total is { } total) _bytes[0] = total;
        if (value.Done != 0) _bytes[(int)value.Stage] = value.Done;
        Show((int)before.Stage, (int)value.Stage);
    }

    private void Show(int before, int stage)
    {
        if (!moving) Ended(before, stage);
        else if (before != stage || !_isDrawn || Stopwatch.GetElapsedTime(_drawn) > s_pause) Draw(stage);
    }

    internal void Complete()
    {
        if (moving) Draw(s_stages.Length);
        else Ended((int)_now.Stage, s_stages.Length);
        _now = new(Stage.Finish);
    }

    public void Dispose()
    {
        if (moving) console.Cursor.Show();
    }

    private void Ended(int from, int to)
    {
        for (var stage = from; stage < to; stage++) _lines.Line($"  {Name(stage)}{Done(stage)}");
    }

    private void Draw(int current)
    {
        if (_isDrawn) console.Cursor.MoveUp(s_stages.Length);
        else console.Cursor.Hide();
        (_isDrawn, _drawn) = (true, Stopwatch.GetTimestamp());
        for (var stage = 0; stage < s_stages.Length; stage++)
        {
            console.Write(new Text("  " + Name(stage)));
            var words = stage < current ? Done(stage) : stage > current ? "waiting" : stage == 0 ? Bar() : Size(_bytes[stage], "working");
            // Spaces wipe what a longer line left behind.
            console.Write(new Text(words.PadRight(Math.Max(0, Math.Min(console.Profile.Width - 1, 72) - 13 - (stage == current && stage == 0 ? BarLength + 2 : 0))) + Environment.NewLine));
        }
    }

    private string Bar()
    {
        var share = _now.Total is > 0 and var total ? (double)_now.Done / total : 0;
        var filled = (int)(share * BarLength);
        console.Write(new Text(new string(_lines.Narrow ? '#' : '━', filled), _lines.Accent));
        console.Write(new Text(new string(_lines.Narrow ? '-' : '─', BarLength - filled) + "  "));
        return FormattableString.Invariant($"{(int)(share * 100),3}%  {_now.Done / 1_000_000} of {(_now.Total ?? 0) / 1_000_000} MB");
    }

    private string Done(int stage) => Size(_bytes[stage], "done");

    private static string Size(long bytes, string word) =>
        bytes < 1_000_000 ? word : FormattableString.Invariant($"{word}  {bytes / 1_000_000} MB");

    private static string Name(int stage) => s_stages[stage].ToString().ToLowerInvariant().PadRight(11);
}
