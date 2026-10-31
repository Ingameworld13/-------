using Ipatsu.Core;

namespace Ipatsu.Tests;

public class MatchTests
{
    private static Round PlayAndEnd(Match match, RoundOutcome outcome, int? winner = null)
    {
        var round = match.StartRound();
        if (outcome == RoundOutcome.Win)
        {
            round.EndWithWin(winner!.Value);
        }
        else
        {
            round.EndWithExhaustiveDraw();
        }

        return round;
    }

    [Fact]
    public void NewMatch_HasFourPlayers_With25000Points_AndOneHuman()
    {
        var match = new Match(new GameSettings { HumanSeat = 2 });

        Assert.Equal(4, match.Players.Count);
        Assert.All(match.Players, p => Assert.Equal(25000, p.Points));
        Assert.Equal(new[] { 2 }, match.Players.Where(p => p.IsHuman).Select(p => p.Seat));
        Assert.Equal(3, match.Players.Count(p => !p.IsHuman));
    }

    [Theory]
    [InlineData(GameMode.Tonsen, 4)]
    [InlineData(GameMode.Hanchan, 8)]
    public void Mode_DefinesTotalRounds(GameMode mode, int expected)
    {
        Assert.Equal(expected, new GameSettings { Mode = mode }.TotalRounds);
    }

    [Fact]
    public void FirstRound_IsEastWithDealerAtStartSeat_AndDealtHands()
    {
        var match = new Match(new GameSettings { StartingDealerSeat = 1, Seed = 5 });

        var round = match.StartRound();

        Assert.Equal(1, round.DealerSeat);
        Assert.Equal(TileKind.East, round.RoundWind);
        Assert.Equal(14, round.Players[1].Hand.Count);
        Assert.Equal(13, round.Players[0].Hand.Count);
    }

    [Fact]
    public void DealerWin_KeepsDealer()
    {
        var match = new Match(new GameSettings { Seed = 1 });
        PlayAndEnd(match, RoundOutcome.Win, winner: 0);

        match.FinishRound();

        Assert.Equal(0, match.DealerSeat);
        Assert.Equal(0, match.RotationCount);
        Assert.False(match.IsOver);
    }

    [Fact]
    public void ExhaustiveDraw_KeepsDealer()
    {
        var match = new Match(new GameSettings { Seed = 1 });
        PlayAndEnd(match, RoundOutcome.ExhaustiveDraw);

        match.FinishRound();

        Assert.Equal(0, match.DealerSeat);
        Assert.Equal(0, match.RotationCount);
    }

    [Fact]
    public void OtherPlayerWin_PassesDealerAround()
    {
        var match = new Match(new GameSettings { Seed = 1 });
        PlayAndEnd(match, RoundOutcome.Win, winner: 2);

        match.FinishRound();

        Assert.Equal(1, match.DealerSeat);
        Assert.Equal(1, match.RotationCount);
    }

    [Fact]
    public void Tonsen_EndsAfterFourDealerRotations_AllRoundsEast()
    {
        var match = new Match(new GameSettings { Mode = GameMode.Tonsen, Seed = 2 });

        for (var i = 0; i < 4; i++)
        {
            Assert.False(match.IsOver);
            var round = match.StartRound();
            Assert.Equal(TileKind.East, round.RoundWind);
            round.EndWithWin((round.DealerSeat + 1) % 4);
            match.FinishRound();
        }

        Assert.True(match.IsOver);
        Assert.Equal(MatchEndReason.RoundsCompleted, match.EndReason);
        Assert.Throws<InvalidOperationException>(() => match.StartRound());
    }

    [Fact]
    public void Hanchan_SwitchesToSouthWind_AfterFourRotations_AndEndsAfterEight()
    {
        var match = new Match(new GameSettings { Mode = GameMode.Hanchan, Seed = 3 });

        for (var i = 0; i < 8; i++)
        {
            Assert.False(match.IsOver);
            var round = match.StartRound();
            Assert.Equal(i < 4 ? TileKind.East : TileKind.South, round.RoundWind);
            Assert.Equal(i % 4, round.DealerSeat);
            round.EndWithWin((round.DealerSeat + 1) % 4);
            match.FinishRound();
        }

        Assert.True(match.IsOver);
        Assert.Equal(MatchEndReason.RoundsCompleted, match.EndReason);
    }

    [Theory]
    [InlineData(-25000, true)]
    [InlineData(-25001, true)]
    [InlineData(-24999, false)]
    public void ZeroOrLessPoints_EndsMatch(int delta, bool expectedOver)
    {
        var match = new Match(new GameSettings { Seed = 1 });
        PlayAndEnd(match, RoundOutcome.Win, winner: 0);

        match.FinishRound(new[] { 0, delta, 0, 0 });

        Assert.Equal(expectedOver, match.IsOver);
        Assert.Equal(expectedOver ? MatchEndReason.PlayerOutOfPoints : null, match.EndReason);
        Assert.Equal(25000 + delta, match.Players[1].Points);
    }

    [Fact]
    public void ExhaustiveDraw_PointsStayUnchanged_WhenNoDeltas()
    {
        var match = new Match(new GameSettings { Seed = 1 });
        PlayAndEnd(match, RoundOutcome.ExhaustiveDraw);

        match.FinishRound();

        Assert.All(match.Players, p => Assert.Equal(25000, p.Points));
    }

    [Fact]
    public void StartRound_ResetsHands_ButKeepsPoints()
    {
        var match = new Match(new GameSettings { Seed = 4 });
        PlayAndEnd(match, RoundOutcome.Win, winner: 0);
        match.FinishRound(new[] { 3000, -1000, -1000, -1000 });

        var round = match.StartRound();

        Assert.Equal(28000, match.Players[0].Points);
        Assert.All(round.Players, p => Assert.Empty(p.Discards));
        Assert.Equal(14, round.Players[0].Hand.Count);
        Assert.Equal(13, round.Players[1].Hand.Count);
    }

    [Fact]
    public void StateGuards_Throw()
    {
        var match = new Match(new GameSettings { Seed = 1 });
        Assert.Throws<InvalidOperationException>(() => match.FinishRound());

        match.StartRound();
        Assert.Throws<InvalidOperationException>(() => match.StartRound());
        Assert.Throws<InvalidOperationException>(() => match.FinishRound());

        match.CurrentRound!.EndWithExhaustiveDraw();
        Assert.Throws<ArgumentException>(() => match.FinishRound(new[] { 1, 2, 3 }));
    }

    [Fact]
    public void SameSeed_GivesSameDeal()
    {
        var a = new Match(new GameSettings { Seed = 99 }).StartRound();
        var b = new Match(new GameSettings { Seed = 99 }).StartRound();

        for (var seat = 0; seat < 4; seat++)
        {
            Assert.Equal(a.Players[seat].Hand.Select(t => t.Id), b.Players[seat].Hand.Select(t => t.Id));
        }
    }
}
