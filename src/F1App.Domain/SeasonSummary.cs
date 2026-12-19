namespace F1App.Domain;

/// <summary>Wording shared by the season hub so counts and the completed state read correctly.</summary>
public static class SeasonSummary
{
    /// <summary>Formats a count with its singular or plural noun.</summary>
    public static string Count(int value, string singular, string? plural = null) =>
        $"{value} {(value == 1 ? singular : plural ?? singular + "s")}";

    /// <summary>Label above the focal card: a next race or the completed season.</summary>
    public static string FocusLabel(bool hasNextRace) => hasNextRace ? "NEXT RACE" : "SEASON COMPLETE";
}
