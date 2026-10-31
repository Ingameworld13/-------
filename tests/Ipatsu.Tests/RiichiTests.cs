using Ipatsu.Core;

namespace Ipatsu.Tests;

public class RiichiTests
{
    // 14 кісток: після скиду 9s рука чекає на 3p. Остання кістка (9s) — щойно взята.
    private const string Tenpai14 = "123456789m 12p 11s 9s";

    // Кістки інших гравців: без пар і послідовностей, 9s не повторюється.
    private const string JunkB = "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3p";
    private const string JunkC = "9m 9p E S W N Wh Rd Gr 4s 7s 3p 3m";

    private static TileKind K(string text) => TileKind.Parse(text);

    private static Round Create(string[] hands, TurnPhase phase = TurnPhase.Discard, bool drawn = true, int seed = 1)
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

        var round = new Round(players, Wall.CreateShuffled(seed), 0, TileKind.East, new Random(seed));
        round.StartFromPreparedHands(0, phase);
        return round;
    }

    private static Round Standard() => Create(new[] { Tenpai14, JunkB, JunkB, JunkB });

    private static Tile Tile9s(Round round) => round.Players[0].Hand.First(t => t.Kind == K("9s"));

    [Fact]
    public void RiichiOptions_ClosedTenpaiHand_ListsDiscardsWithWaits()
    {
        var options = Standard().RiichiOptions();

        var only = Assert.Single(options);
        Assert.Equal(K("9s"), only.Key);
        Assert.Equal(new[] { K("3p") }, only.Value);
    }

    [Fact]
    public void RiichiOptions_Requirements()
    {
        var poor = Standard();
        poor.Players[0].Points = 999;
        Assert.Empty(poor.RiichiOptions());

        var exactly = Standard();
        exactly.Players[0].Points = 1000;
        Assert.NotEmpty(exactly.RiichiOptions());

        var shortWall = Standard();
        while (shortWall.Wall.RemainingLive > 3)
        {
            shortWall.Wall.DrawLive();
        }

        Assert.Empty(shortWall.RiichiOptions());

        var fourLeft = Standard();
        while (fourLeft.Wall.RemainingLive > 4)
        {
            fourLeft.Wall.DrawLive();
        }

        Assert.NotEmpty(fourLeft.RiichiOptions());

        var open = Standard();
        open.Players[0].AddMeld(new Meld(MeldKind.Chi, new[] { new Tile(K("1m"), 3), new Tile(K("2m"), 3), new Tile(K("3m"), 3) }, true, 3));
        Assert.Empty(open.RiichiOptions());

        var notTenpai = Create(new[] { "123456789m 12p 1s 5s 9s", JunkB, JunkB, JunkB });
        Assert.Empty(notTenpai.RiichiOptions());
    }

    [Fact]
    public void DeclareRiichi_PaysStake_MarksDiscard_AndStartsIppatsu()
    {
        var round = Standard();

        var discard = round.DeclareRiichi(Tile9s(round));

        Assert.True(discard.IsRiichiDeclaration);
        var player = round.Players[0];
        Assert.True(player.IsRiichi);
        Assert.True(player.IppatsuEligible);
        Assert.True(player.IsDoubleRiichi); // перший скид і жодних злиттів
        Assert.Equal(24000, player.Points);
        Assert.Equal(1, round.RiichiSticks);
        Assert.Equal(TurnPhase.Draw, round.Phase);
        Assert.Equal(1, round.CurrentSeat);
    }

    [Fact]
    public void DeclareRiichi_AllowedWithExactly1000Points_LeavingZero()
    {
        var round = Standard();
        round.Players[0].Points = 1000;

        round.DeclareRiichi(Tile9s(round));

        Assert.Equal(0, round.Players[0].Points);
    }

    [Fact]
    public void DeclareRiichi_NotDoubleRiichi_AfterEarlierDiscard()
    {
        var round = Create(new[] { "E " + Tenpai14, JunkB, JunkB, JunkB });
        round.Players[0].DiscardFromHand(round.Players[0].Hand.First(t => t.Kind == K("E")));

        round.DeclareRiichi(Tile9s(round));

        Assert.True(round.Players[0].IsRiichi);
        Assert.False(round.Players[0].IsDoubleRiichi);
    }

    [Fact]
    public void DeclareRiichi_NotDoubleRiichi_AfterSomeoneCalled()
    {
        var round = Create(new[] { Tenpai14, JunkB, JunkB, JunkB });
        // хтось інший уже зробив злиття
        var field = typeof(Round).GetProperty(nameof(Round.AnyCallMade))!;
        field.SetValue(round, true);

        round.DeclareRiichi(Tile9s(round));

        Assert.False(round.Players[0].IsDoubleRiichi);
    }

    [Fact]
    public void DeclareRiichi_WithWrongDiscard_Throws()
    {
        var round = Standard();

        Assert.Throws<InvalidOperationException>(() =>
            round.DeclareRiichi(round.Players[0].Hand.First(t => t.Kind == K("1m"))));
        Assert.Equal(25000, round.Players[0].Points);
        Assert.False(round.Players[0].IsRiichi);
    }

    [Fact]
    public void RonOnRiichiDiscard_MeansRiichiIsNotEstablished_NoStakePaid()
    {
        var round = Standard();
        round.RonEvaluator = (_, seat) => seat == 1;
        round.DeclareRiichi(Tile9s(round));

        round.SubmitReaction(1, Reaction.Ron);

        Assert.True(round.IsEnded);
        Assert.False(round.Players[0].IsRiichi);
        Assert.Equal(25000, round.Players[0].Points);
        Assert.Equal(0, round.RiichiSticks);
    }

    [Fact]
    public void RiichiDiscardCalledByPon_RiichiStillStands_ButIppatsuIsBroken()
    {
        var round = Create(new[]
        {
            Tenpai14,
            JunkC,
            "9s 9s 9m 9p E S W N Wh Rd Gr 4s 7s",
            JunkC,
        });
        round.DeclareRiichi(Tile9s(round));
        Assert.Equal(TurnPhase.Reaction, round.Phase);

        round.SubmitReaction(2, Reaction.Pon);

        Assert.True(round.Players[0].IsRiichi);
        Assert.Equal(24000, round.Players[0].Points);
        Assert.Equal(1, round.RiichiSticks);
        Assert.False(round.Players[0].IppatsuEligible);
        Assert.True(round.AnyCallMade);
        Assert.Single(round.Players[2].Melds);
    }

    [Fact]
    public void PlayerInRiichi_CannotBeCalledFrom_OnlyRon()
    {
        var round = Create(new[]
        {
            Tenpai14,
            "9s 9s 9m 9p E S W N Wh Rd Gr 4s 7s",
            JunkC,
            JunkC,
        });
        round.Players[1].IsRiichi = true;
        round.RonEvaluator = (_, seat) => seat == 1;

        round.DiscardTile(Tile9s(round));

        Assert.Equal(TurnPhase.Reaction, round.Phase);
        var options = round.GetReactionOptions(1);
        Assert.True(options.CanRon);
        Assert.False(options.CanPon);
        Assert.False(options.CanKan);
        Assert.Empty(options.Chi);
    }

    [Fact]
    public void AfterRiichi_OnlyDrawnTileCanBeDiscarded_AndIppatsuEnds()
    {
        var round = Standard();
        var player = round.Players[0];
        player.IsRiichi = true;
        player.IppatsuEligible = true;

        Assert.True(round.MustDiscardDrawnTile);
        Assert.Throws<InvalidOperationException>(() =>
            round.DiscardTile(player.Hand.First(t => t.Kind == K("1m"))));
        Assert.True(player.IppatsuEligible);

        round.DiscardTile(player.LastDraw!.Value);

        Assert.False(player.IppatsuEligible);
        Assert.Equal(K("9s"), player.Discards[0].Tile.Kind);
        Assert.False(round.MustDiscardDrawnTile);
    }

    [Fact]
    public void NoSecondRiichi()
    {
        var round = Standard();
        round.Players[0].IsRiichi = true;

        Assert.Empty(round.RiichiOptions());
    }

    [Fact]
    public void ClosedKan_InRiichi_AllowedOnlyWhenWaitsStayTheSame()
    {
        var same = Create(new[] { "111456789m 23p 55s 1m", JunkB, JunkB, JunkB });
        same.Players[0].IsRiichi = true;
        Assert.Equal(new[] { K("1m") }, same.ClosedKanOptions());
        same.DeclareClosedKan(K("1m"));
        Assert.True(same.Players[0].IsHandClosed);
        Assert.Equal(11, same.Players[0].Hand.Count);

        var changed = Create(new[] { "1112456789m 123p 1m", JunkB, JunkB, JunkB });
        changed.Players[0].IsRiichi = true;
        Assert.Empty(changed.ClosedKanOptions());
    }

    [Fact]
    public void ClosedKan_InRiichi_OnlyWithTheJustDrawnTile()
    {
        // четверта «1m» уже в руці, але взята була інша кістка
        var round = Create(new[] { "1111m 456789m 23p 55s 9s", JunkB, JunkB, JunkB });
        round.Players[0].IsRiichi = true;

        Assert.Empty(round.ClosedKanOptions());
    }
}
