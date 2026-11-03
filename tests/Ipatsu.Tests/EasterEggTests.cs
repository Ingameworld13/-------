using Ipatsu.Core;

namespace Ipatsu.Tests;

public class EasterEggTests
{
    private static readonly string[] Yakuza = { "Y", "A", "K", "U", "Z", "A" };

    private static bool Type(SecretCode code, params string[] keys)
    {
        var hit = false;
        foreach (var key in keys)
        {
            hit = code.Push(key);
        }

        return hit;
    }

    [Fact]
    public void SecretCode_FiresOnlyForTheExactSequence()
    {
        Assert.True(Type(new SecretCode(Yakuza), Yakuza));
        Assert.True(Type(new SecretCode(Yakuza), "X", "Y", "Y", "A", "K", "U", "Z", "A"));
        Assert.False(Type(new SecretCode(Yakuza), "Y", "A", "K", "U", "A", "Z"));
        Assert.False(Type(new SecretCode(Yakuza), "Y", "A", "K", "U", "Z"));
        Assert.False(Type(new SecretCode(Yakuza), "A", "Z", "U", "K", "A", "Y"));
        Assert.False(Type(new SecretCode(Yakuza), "Y", "A", "K", "X", "U", "Z", "A"));
    }

    [Fact]
    public void SecretCode_ResetForgetsTypedKeys()
    {
        var code = new SecretCode(Yakuza);
        Type(code, "Y", "A", "K");
        code.Reset();
        Assert.False(Type(code, "U", "Z", "A"));
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0, 1, 2)]
    [InlineData(0, 2, 3)]
    [InlineData(0, 3, 4)]
    [InlineData(2, 1, 5)]
    [InlineData(3, 3, 6)]
    public void RiggedStart_GivesHumanAllThirteenOrphans(int humanSeat, int dealerSeat, int seed)
    {
        var match = new Match(new GameSettings { HumanSeat = humanSeat, StartingDealerSeat = dealerSeat, Seed = seed });
        match.RigHumanStartingHand(Match.ThirteenOrphans());

        var round = match.StartRound();
        var hand = round.Players[humanSeat].Hand.Select(t => t.Kind).ToList();

        foreach (var orphan in Match.ThirteenOrphans())
        {
            Assert.Contains(orphan, hand);
        }

        Assert.Equal(13, Match.ThirteenOrphans().Count);

        // набір кісток лишається цілим: жодна кістка не дублюється і не губиться
        var live = round.Wall.RemainingLive;
        var all = round.Players.SelectMany(p => p.Hand)
            .Concat(Enumerable.Range(0, live).Select(_ => round.Wall.DrawLive()))
            .ToList();
        Assert.Equal(all.Count, all.Select(tile => tile.Id).Distinct().Count());
        Assert.Equal(Tile.Count - Wall.DeadWallSize, all.Count);
    }

    [Fact]
    public void RiggedStart_AppliesToTheFirstRoundOnly()
    {
        var match = new Match(new GameSettings { Seed = 11 });
        match.RigHumanStartingHand(Match.ThirteenOrphans());
        var first = match.StartRound();
        Assert.Equal(13, Match.ThirteenOrphans().Intersect(first.Players[0].Hand.Select(t => t.Kind)).Count());

        first.EndWithExhaustiveDraw();
        match.FinishRound();
        var second = match.StartRound();
        var orphans = Match.ThirteenOrphans().Intersect(second.Players[0].Hand.Select(t => t.Kind)).Count();
        Assert.True(orphans < 13, "Наступна роздача має бути звичайною.");
    }
}
