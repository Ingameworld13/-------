using Ipatsu.Core;

namespace Ipatsu.Tests;

public class RoundTests
{
    /// <summary>Якщо після скиду відкрилось вікно реакції, усі пасують.</summary>
    private static void Settle(Round round)
    {
        if (round.Phase == TurnPhase.Reaction)
        {
            round.ResolveReactions();
        }
    }

    private static Round CreateRound(int dealerSeat = 0, int seed = 1)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"P{i}", i == 0 ? PlayerKind.Human : PlayerKind.Bot, 25000))
            .ToList();
        return new Round(players, Wall.CreateShuffled(seed), dealerSeat, TileKind.East);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Deal_Gives13ToEach_And14ToDealer(int dealer)
    {
        var round = CreateRound(dealer);
        round.Deal();

        for (var seat = 0; seat < 4; seat++)
        {
            Assert.Equal(seat == dealer ? 14 : 13, round.Players[seat].Hand.Count);
        }

        Assert.Equal(122 - 53, round.Wall.RemainingLive);
        Assert.Equal(dealer, round.CurrentSeat);
        Assert.Equal(TurnPhase.Discard, round.Phase);
        Assert.NotNull(round.Players[dealer].LastDraw);
    }

    [Fact]
    public void Deal_GivesUniqueSortedHands()
    {
        var round = CreateRound();
        round.Deal();

        var ids = round.Players.SelectMany(p => p.Hand).Select(t => t.Id).ToList();
        Assert.Equal(53, ids.Count);
        Assert.Equal(53, ids.Distinct().Count());
        Assert.All(round.Players, p => Assert.Equal(p.Hand.OrderBy(t => t).ToList(), p.Hand.ToList()));
    }

    [Fact]
    public void Deal_Twice_Throws()
    {
        var round = CreateRound();
        round.Deal();
        Assert.Throws<InvalidOperationException>(round.Deal);
    }

    [Fact]
    public void SeatWinds_StartFromDealer()
    {
        var round = CreateRound(dealerSeat: 2);

        Assert.Equal(TileKind.East, round.SeatWind(2));
        Assert.Equal(TileKind.South, round.SeatWind(3));
        Assert.Equal(TileKind.West, round.SeatWind(0));
        Assert.Equal(TileKind.North, round.SeatWind(1));
        Assert.True(round.IsDealer(2));
        Assert.False(round.IsDealer(0));
    }

    [Fact]
    public void LeftOf_IsPreviousPlayerInTurnOrder()
    {
        Assert.Equal(3, Round.LeftOf(0));
        Assert.Equal(0, Round.LeftOf(1));
        Assert.Equal(1, Round.NextSeat(0));
        Assert.Equal(0, Round.NextSeat(3));
    }

    [Fact]
    public void Discard_PassesTurnToNextSeat_ThenDrawThenDiscard()
    {
        var round = CreateRound(dealerSeat: 3);
        round.Deal();
        var tile = round.CurrentPlayer.Hand[0];

        var discard = round.DiscardTile(tile);
        Settle(round);

        Assert.Equal(tile, discard.Tile);
        Assert.Equal(13, round.Players[3].Hand.Count);
        Assert.Single(round.Players[3].Discards);
        Assert.Equal(0, round.CurrentSeat);
        Assert.Equal(TurnPhase.Draw, round.Phase);
        Assert.Equal(3, round.LastDiscardSeat);
        Assert.Same(discard, round.LastDiscard);

        round.Draw();
        Assert.Equal(14, round.Players[0].Hand.Count);
        Assert.Equal(TurnPhase.Discard, round.Phase);
        Assert.Null(round.Players[3].LastDraw);
    }

    [Fact]
    public void WrongPhaseOrTile_Throws()
    {
        var round = CreateRound();
        Assert.Throws<InvalidOperationException>(() => round.Draw());

        round.Deal();
        Assert.Throws<InvalidOperationException>(() => round.Draw());
        var foreign = round.Players[1].Hand[0];
        Assert.Throws<ArgumentException>(() => round.DiscardTile(foreign));
    }

    [Fact]
    public void TurnTo_SkipsPlayers_AndRequiresDiscardWithoutDraw()
    {
        var round = CreateRound();
        round.Deal();
        round.DiscardTile(round.CurrentPlayer.Hand[0]);
        Settle(round);

        round.TurnTo(2);

        Assert.Equal(2, round.CurrentSeat);
        Assert.Equal(TurnPhase.Discard, round.Phase);
        round.DiscardTile(round.CurrentPlayer.Hand[0]);
        Settle(round);
        Assert.Equal(3, round.CurrentSeat);
        Assert.Equal(TurnPhase.Draw, round.Phase);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 2)]
    public void FullRound_EndsInExhaustiveDraw_After70Discards(int dealer, int seed)
    {
        var round = CreateRound(dealer, seed);
        round.Deal();
        var discards = 0;

        while (!round.IsEnded)
        {
            if (round.Phase == TurnPhase.Draw)
            {
                round.Draw();
            }

            round.DiscardTile(round.CurrentPlayer.Hand[^1]);
            Settle(round);
            discards++;
        }

        Assert.Equal(70, discards);
        Assert.True(round.Wall.IsExhausted);
        Assert.Equal(RoundOutcome.ExhaustiveDraw, round.Result!.Outcome);
        Assert.Null(round.Result.WinnerSeat);
        Assert.Equal(70, round.Players.Sum(p => p.Discards.Count));
        Assert.Throws<InvalidOperationException>(() => round.Draw());
    }

    [Fact]
    public void Player_HandIsClosed_WithoutOpenMelds()
    {
        var round = CreateRound();
        round.Deal();
        var player = round.Players[1];
        Assert.True(player.IsHandClosed);

        var tiles = player.Hand.Take(4).ToList();
        player.AddMeld(new Meld(MeldKind.Kan, tiles, IsOpen: false));
        Assert.True(player.IsHandClosed);

        player.AddMeld(new Meld(MeldKind.Pon, tiles.Take(3).ToList(), IsOpen: true, FromSeat: 0));
        Assert.False(player.IsHandClosed);
    }
}
