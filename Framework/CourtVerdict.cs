namespace DontComitCrimes.Framework;

/// <summary>The outcome of a court hearing, shown in the verdict panel.</summary>
internal sealed class CourtVerdict
{
    public bool Won { get; init; }
    public string LawyerName { get; init; } = "";
    public double Chance { get; init; }
    public int FeePaid { get; init; }
    public int Fine { get; init; }
    public int JailDays { get; init; }
    public string Headline { get; init; } = "";
    public string Detail { get; init; } = "";
}
