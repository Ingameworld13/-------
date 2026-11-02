using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Д1c: рішення ShantenBot про Пон/Ти/Кан/Риити.</summary>
public class ShantenBotCallTests
{
    private const string Seat0Discarder = "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3p 1m";
    private const string JunkC = "1m 1p 1s 2p 4p E S W N Wh Gr 3s 8s";

    private static TileKind K(string text) => TileKind.Parse(text);

    private static Round Create(string[] hands, TurnPhase phase, bool drawn)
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
                players[seat].Receive(tile, isDraw: drawn && seat == 0 && i == list.Count - 1);
            }
        }

        var round = new Round(players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        round.StartFromPreparedHands(0, phase);
        return round;
    }

    /// <summary>Сидіння 0 скидає <paramref name="kind"/>; повертає раунд у фазі реакції.</summary>
    private static Round AfterSeat0Discards(string seat1Hand, string kind)
    {
        var round = Create(new[] { Seat0Discarder, seat1Hand, JunkC, JunkC }, TurnPhase.Discard, drawn: true);
        round.DiscardTile(round.Players[0].Hand.First(t => t.Kind == K(kind)));
        Assert.Equal(TurnPhase.Reaction, round.Phase);
        return round;
    }

    [Fact]
    public void Pon_OnDragonPair_IsTaken()
    {
        var round = AfterSeat0Discards("123m 456p 789s 4m 5m Rd Rd", "Rd");
        Assert.Equal(ReactionType.Pon, new ShantenBot().ChooseReaction(round, 1).Type);
    }

    [Fact]
    public void Pon_OnNonYakuhaiTerminalPair_IsRefused()
    {
        var round = AfterSeat0Discards("123m 456p 789s 4m 5m 9p 9p", "9p");
        Assert.Equal(ReactionType.Pass, new ShantenBot().ChooseReaction(round, 1).Type);
    }

    [Fact]
    public void Chi_OnAllSimplesHand_WhenItImprovesShanten_IsTaken()
    {
        var round = AfterSeat0Discards("234m 567p 68s 33m 45p 2s", "3p");
        var reaction = new ShantenBot().ChooseReaction(round, 1);
        Assert.Equal(ReactionType.Chi, reaction.Type);
        Assert.True(round.GetReactionOptions(1).Allows(reaction));
    }

    [Fact]
    public void Chi_WhenKuitanIsOff_IsRefused()
    {
        var round = AfterSeat0Discards("234m 567p 68s 33m 45p 2s", "3p");
        round.Kuitan = false;
        Assert.Equal(ReactionType.Pass, new ShantenBot().ChooseReaction(round, 1).Type);
    }

    [Fact]
    public void ClosedKan_WhenShantenDoesNotWorsen_IsDeclared()
    {
        var round = Create(new[] { "123p 456p 789s 5m 5m 5m 5m E", JunkC, JunkC, JunkC }, TurnPhase.Discard, drawn: true);
        Assert.Equal(K("5m"), new ShantenBot().ChooseKan(round, 0));
    }

    [Fact]
    public void Riichi_OnClosedTenpaiHand_IsDeclaredWithAllowedDiscard()
    {
        var round = Create(
            new[] { "123456789m 12p 11s 9s", "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3p", JunkC, JunkC },
            TurnPhase.Discard,
            drawn: true);
        var tile = new ShantenBot().ChooseRiichi(round, 0);
        Assert.NotNull(tile);
        Assert.Contains(tile!.Value.Kind, round.RiichiOptions().Keys);
    }

    [Fact]
    public void Riichi_OnHandThatIsNotTenpai_IsNotDeclared()
    {
        var round = Create(new[] { Seat0Discarder, JunkC, JunkC, JunkC }, TurnPhase.Discard, drawn: true);
        Assert.Null(new ShantenBot().ChooseRiichi(round, 0));
    }
}
