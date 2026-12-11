using Ingat.Application.Scoring;
using Xunit;

namespace Ingat.Infrastructure.Tests.Objectives;

public class ActionScoringTests
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    [InlineData(3, 0)]
    [InlineData(5, 0)]
    public void CorrectActions_ScoreByNumberOfTries(int attempts, int expected) =>
        Assert.Equal(expected, ActionScoring.ForCorrect(attempts));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 0)]
    public void CorrectButUnhealthyActions_ScoreAtMostOne(int attempts, int expected) =>
        Assert.Equal(expected, ActionScoring.ForCorrect(attempts, healthy: false));

    [Fact]
    public void IncorrectActions_ScoreZero() => Assert.Equal(0, ActionScoring.ForIncorrect);

    [Fact]
    public void ZeroAttempts_IsNotAllowed() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => ActionScoring.ForCorrect(0));
}
