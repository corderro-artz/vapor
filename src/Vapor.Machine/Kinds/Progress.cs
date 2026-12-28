namespace Vapor.Machine.Kinds;

public enum Stage { Download, Check, Unpack, Finish }

/// <param name="Stage">What is going on. The stages before it are done.</param>
/// <param name="Done">Bytes so far.</param>
/// <param name="Total">All bytes, if that is known.</param>
public readonly record struct StageProgress(Stage Stage, long Done = 0, long? Total = null);

/// <summary>Turns the bytes of one stage into progress of the whole. It passes them on at once, unlike .NET's own.</summary>
internal sealed class StageBytes(Stage stage, long? total, IProgress<StageProgress> progress) : IProgress<long>
{
    public void Report(long value) => progress.Report(new(stage, value, total));
}
