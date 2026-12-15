namespace AuroraRgb.Profiles.CSGO.GSI.Nodes;

/// <summary>
/// Class representing team information
/// </summary>
public class MapTeamNode
{
    public static readonly MapTeamNode Default = new();

    /// <summary>
    /// Team score
    /// </summary>
    public int Score { get; set; }

    /// <summary>
    /// Number of rounds the team has lost in a row
    /// </summary>
    public int ConsecutiveRoundLosses { get; set; }

    /// <summary>
    /// Remaining Timeouts
    /// </summary>
    public int TimeoutsRemaining { get; set; }

    /// <summary>
    /// Number of matches the team has won in the series
    /// </summary>
    public int MatchesWonThisSeries { get; set; }
}
