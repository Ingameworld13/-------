using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Рішення замовника: Риити неможливе, якщо всі очікувані кістки вже вичерпані.</summary>
public class RiichiDeadWaitTests
{
    // Після скиду 9s рука чекає лише на 3p.
    private const string Tenpai14 = "123456789m 12p 11s 9s";
    private const string Junk = "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3m";

    private static TileKind K(string text) => TileKind.Parse(text);

    private static Round Create(string[] hands)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"P{i}", PlayerKind.Bot, 25000))
            .ToList();
        var copies = new int[TileKind.Count];
        for (var seat = 0; seat < 4; seat++)
        {
            var list = TileKind.ParseMany(hands[seat]);
            for (var i = 0; i < list.Count; i++)
            {
                var tile = new Tile(list[i], copies[list[i].Index]++);
                players[seat].Receive(tile, isDraw: seat == 0 && i == list.Count - 1);
            }
        }

        var round = new Round(players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        round.StartFromPreparedHands(0, TurnPhase.Discard);
        return round;
    }

    /// <summary>Гравець 1 скидає <paramref name="count"/> копій 3p (вони стають видимими всім).</summary>
    private static Round WithThreePDiscarded(int count)
    {
        var round = Create(new[]
        {
            Tenpai14,
            "3p 3p 3p 3p 9m 9p 9s E S W N Wh Rd",
            Junk,
            Junk,
        });
        for (var i = 0; i < count; i++)
        {
            var tile = round.Players[1].Hand.First(t => t.Kind == K("3p"));
            round.Players[1].DiscardFromHand(tile);
        }

        return round;
    }

    [Fact]
    public void RiichiOptions_AllWaitsExhausted_NoRiichi()
    {
        var round = WithThreePDiscarded(4);

        Assert.Empty(round.RiichiOptions());
        Assert.Equal(0, round.UnseenCount(0, K("3p")));
    }

    [Fact]
    public void RiichiOptions_OneCopyStillUnseen_RiichiAllowed()
    {
        var round = WithThreePDiscarded(3);

        var only = Assert.Single(round.RiichiOptions());
        Assert.Equal(K("9s"), only.Key);
        Assert.Equal(1, round.UnseenCount(0, K("3p")));
    }

    [Fact]
    public void UnseenCount_CountsOwnHandAndDoraIndicators()
    {
        var round = WithThreePDiscarded(0);

        // У руці гравця 0 немає 3p, скидів ще немає — усі 4 копії невидимі.
        Assert.Equal(4, round.UnseenCount(0, K("3p")));

        // Своя рука видима: у ній одна 9m, ще 3 невидимі.
        Assert.Equal(3, round.UnseenCount(0, K("9m")));
    }

    [Fact]
    public void DeclareRiichi_OnDeadWait_IsRejected()
    {
        var round = WithThreePDiscarded(4);
        var tile = round.Players[0].Hand.First(t => t.Kind == K("9s"));

        Assert.Throws<InvalidOperationException>(() => round.DeclareRiichi(tile));
    }
}
