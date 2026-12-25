namespace Csharp_Rojko_2;

public class RaceResult
{
    public long Id { get; set; }
    public string Driver { get; set; } = string.Empty;
    public string Car { get; set; } = string.Empty;
    public string Track { get; set; } = string.Empty;
    public int LapSeconds { get; set; }
}
