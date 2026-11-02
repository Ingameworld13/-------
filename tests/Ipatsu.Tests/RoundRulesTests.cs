using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Рішення замовника, які варто закріпити окремими тестами.</summary>
public class RoundRulesTests
{
    private const string JunkB = "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3p";
    private const string Tenpai13 = "123456789m 123p 5s"; // чекає на 5s (танкі), є Ітцу
    private const string Tenpai14 = "123456789m 12p 11s 9s"; // скид 9s дає тенпай на 3p

    private static TileKind K(string text) => TileKind.Parse(text);

    private static Round Create(string[] hands, bool lastTileIsDraw = true)
    {
        var players = Enumerable.Range(0, 4).Select(i => new Player(i, $"P{i}", PlayerKind.Bot, 25000)).ToList();
        var copies = new int[TileKind.Count];
        for (var seat = 0; seat < 4; seat++)
        {
            var list = TileKind.ParseMany(hands[seat]);
            for (var i = 0; i < list.Count; i++)
            {
                var tile = new Tile(list[i], copies[list[i].Index]++);
                players[seat].Receive(tile, isDraw: lastTileIsDraw && seat == 0 && i == list.Count - 1);
            }
        }

        var round = new Round(players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        round.StartFromPreparedHands(0, TurnPhase.Discard);
        return round;
    }

    [Fact]
    public void Ron_OnYourOwnEarlierDiscard_IsNotForbidden()
    {
        // гравець 2 чекає на 5s і сам раніше скинув 5s — за рішенням замовника Рон усе одно дозволений
        var round = Create(new[]
        {
            "5s " + JunkB,
            JunkB,
            Tenpai13 + " 5s",
            JunkB,
        });
        var player = round.Players[2];
        player.DiscardFromHand(player.Hand.First(t => t.Kind == K("5s")));
        Assert.Single(player.Discards);

        round.DiscardTile(round.Players[0].Hand.First(t => t.Kind == K("5s")));

        Assert.Equal(TurnPhase.Reaction, round.Phase);
        Assert.True(round.GetReactionOptions(2).CanRon);
        round.SubmitReaction(2, Reaction.Ron);
        Assert.Equal(RoundOutcome.Win, round.Result!.Outcome);
        Assert.Equal(2, round.Result.WinnerSeat);
        Assert.Equal(0, round.Result.FromSeat);
    }

    [Fact]
    public void PassedRon_BlocksRonOnTheNextDiscard_UntilOwnTurn()
    {
        var round = Create(new[]
        {
            "5s " + JunkB,
            JunkB,
            Tenpai13,
            JunkB + " 5s",
        });

        round.DiscardTile(round.Players[0].Hand.First(t => t.Kind == K("5s")));
        Assert.True(round.GetReactionOptions(2).CanRon);
        round.SubmitReaction(2, Reaction.Pass);
        Assert.True(round.Players[2].TemporaryFuriten);

        // та сама кістка від іншого гравця: Рон до власного ходу недоступний
        round.TurnTo(3);
        round.DiscardTile(round.Players[3].Hand.First(t => t.Kind == K("5s")));
        Assert.False(round.PendingReactions.ContainsKey(2));
    }

    [Fact]
    public void PassedRon_ExpiresOnOwnDraw_ButNotInRiichi()
    {
        var round = Create(new[] { JunkB, JunkB, JunkB, JunkB }, lastTileIsDraw: false);

        round.Players[2].TemporaryFuriten = true;
        round.StartFromPreparedHands(2, TurnPhase.Draw);
        round.Draw();
        Assert.False(round.Players[2].TemporaryFuriten);

        round.Players[1].TemporaryFuriten = true;
        round.Players[1].IsRiichi = true;
        round.StartFromPreparedHands(1, TurnPhase.Draw);
        round.Draw();
        Assert.True(round.Players[1].TemporaryFuriten);
    }

    [Fact]
    public void RiichiStake_IsNotReturned_WhenTheRoundIsADraw()
    {
        var round = Create(new[] { Tenpai14, JunkB, JunkB, JunkB });
        round.DeclareRiichi(round.Players[0].Hand.First(t => t.Kind == K("9s")));
        Assert.Equal(24000, round.Players[0].Points);
        Assert.Equal(1, round.RiichiSticks);

        round.EndWithExhaustiveDraw();

        // гравець 0 — єдиний готовий: +3000 від неготових; 1000 ставки Риити нікому не повертається
        Assert.Equal(new[] { 3000, -1000, -1000, -1000 }, round.Result!.PointDeltas);
        Assert.Equal(0, round.Result.PointDeltas!.Sum());
    }

    [Fact]
    public void Winner_TakesAllRiichiSticks_ButTheyVanishOnDraw_InAWholeMatch()
    {
        var match = new Match(new GameSettings { Seed = 3 });
        var round = match.StartRound();
        round.EndWithExhaustiveDraw();
        var deltas = round.Result!.PointDeltas!;

        match.FinishRound();

        // нічия не створює і не губить очок понад виплати за готовність
        Assert.Equal(100000 + deltas.Sum(), match.Players.Sum(p => p.Points));
        Assert.Equal(0, deltas.Sum());
    }
}
