using Ipatsu.Stress;

namespace Ipatsu.Tests;

/// <summary>Короткий варіант стрес-тесту, щоб ловити регресії при звичайному `dotnet test`.
/// Повний прогін на 10 000 партій: `dotnet run --project tests/Ipatsu.Stress -c Release -- --matches 10000`.</summary>
public class SimulationSmokeTests
{
    [Fact]
    public void FortyMatches_AreFullyPlayed_WithoutInvariantViolations()
    {
        var report = Simulator.Run(new SimulationOptions { Matches = 40, FirstSeed = 500, Threads = 4 });

        Assert.True(report.Failures.Count == 0, string.Join(Environment.NewLine, report.Failures));
        Assert.Equal(40, report.MatchesCompleted);
        Assert.True(report.Rounds >= 40);
        Assert.True(report.Tsumo + report.Ron > 0);
        Assert.True(report.Draws > 0);
    }

    [Fact]
    public void SameSeed_ReplaysTheSameMatch()
    {
        var options = new SimulationOptions { FirstSeed = 77 };

        var first = Simulator.RunMatch(3, options);
        var second = Simulator.RunMatch(3, options);

        Assert.Empty(first.Failures);
        Assert.Equal(first.Steps, second.Steps);
        Assert.Equal(first.Rounds, second.Rounds);
        Assert.Equal(first.Ron, second.Ron);
        Assert.Equal(first.Tsumo, second.Tsumo);
        Assert.Equal(first.YakuCounts.OrderBy(p => p.Key), second.YakuCounts.OrderBy(p => p.Key));
    }
}
