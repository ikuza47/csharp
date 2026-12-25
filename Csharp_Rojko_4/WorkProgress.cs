namespace Csharp_Rojko_4;

public sealed class WorkProgress(string stage, long done, long total)
{
    public string Stage { get; } = stage;
    public long Done { get; } = done;
    public long Total { get; } = total;

    public int Percent => Total > 0 ? (int)(Done * 100L / Total) : 0;
}
