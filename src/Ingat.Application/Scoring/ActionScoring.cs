namespace Ingat.Application.Scoring;

/// <summary>
/// Points for one action (objectives doc):
/// +2 correct on the first try, +1 correct on the second try, 0 for a wrong action or a correct one after three or more tries,
/// and at most +1 when the action is correct but not healthy (for example deleting a phishing mail without reporting it).
/// </summary>
public static class ActionScoring
{
    public const int MaxPoints = 2;
    public const int MaxAttempts = 3;

    public static int ForCorrect(int attempts, bool healthy = true)
    {
        if (attempts < 1) throw new ArgumentOutOfRangeException(nameof(attempts), "Attempts start at 1.");

        int points = attempts switch { 1 => 2, 2 => 1, _ => 0 };
        return healthy ? points : Math.Min(points, 1);
    }

    public const int ForIncorrect = 0;
}
