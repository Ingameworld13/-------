using Ipatsu.Core;

namespace Ipatsu.Tests;

public class ReactionTests
{
    // Кістки без пар і послідовностей між собою (не дають жодних реакцій).
    private const string Junk13 = "1m 9m 1p 9p 1s 9s E S W N Wh Rd Gr";
    private const string Junk11 = "1p 9p 1s 9s E S W N Wh Rd Gr";
    private const string Junk10 = "1p 9p 1s 9s E S W N Wh Rd";

    private static TileKind K(string text) => TileKind.Parse(text);

    /// <summary>Створює раунд із заданими руками. Якщо <paramref name="drawn"/> — остання кістка поточного гравця вважається взятою.</summary>
    private static Round Create(
        string[] hands, int currentSeat, TurnPhase phase, bool drawn = false, int seed = 1, PlayerKind[]? kinds = null)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"P{i}", kinds?[i] ?? PlayerKind.Bot, 25000))
            .ToList();
        var copies = new int[TileKind.Count];
        for (var seat = 0; seat < 4; seat++)
        {
            var list = TileKind.ParseMany(hands[seat]);
            for (var i = 0; i < list.Count; i++)
            {
                var tile = new Tile(list[i], copies[list[i].Index]++);
                players[seat].Receive(tile, isDraw: drawn && seat == currentSeat && i == list.Count - 1);
            }
        }

        var round = new Round(players, Wall.CreateShuffled(seed), 0, TileKind.East, new Random(seed));
        round.StartFromPreparedHands(currentSeat, phase);
        return round;
    }

    private static Tile Discard3m(Round round) => round.DiscardTile(round.Players[0].Hand.First(t => t.Kind == K("3m"))).Tile;

    private static string[] ChiAndPonTable() => new[]
    {
        "3m " + Junk13,
        "1m 2m 4m 5m 9p 9s E S W N Wh Rd Gr",
        "3m 3m " + Junk11,
        Junk13,
    };

    [Fact]
    public void NoReaction_PassesTurnToNextPlayer()
    {
        var round = Create(new[] { "5m " + Junk13, Junk13, Junk13, Junk13 }, 0, TurnPhase.Discard);

        round.DiscardTile(round.Players[0].Hand.First(t => t.Kind == K("5m")));

        Assert.Equal(TurnPhase.Draw, round.Phase);
        Assert.Equal(1, round.CurrentSeat);
        Assert.Empty(round.PendingReactions);
    }

    [Fact]
    public void Chi_OnlyForPlayerToTheRightOfDiscarder_WithAllCombinations()
    {
        var round = Create(new[]
        {
            "3m " + Junk13,
            "1m 2m 4m 5m 9p 9s E S W N Wh Rd Gr",
            "4m 5m " + Junk11,
            Junk13,
        }, 0, TurnPhase.Discard);

        Discard3m(round);

        Assert.Equal(TurnPhase.Reaction, round.Phase);
        Assert.Equal(new[] { 1 }, round.PendingReactions.Keys);
        var options = round.GetReactionOptions(1);
        Assert.Equal(3, options.Chi.Count);
        Assert.False(options.CanPon);
        Assert.False(options.CanKan);
        Assert.False(round.GetReactionOptions(2).Any);
        Assert.Equal(0, Round.LeftOf(1));
    }

    [Fact]
    public void Chi_Claim_MakesOpenMeld_AndClaimerDiscardsWithoutDrawing()
    {
        var round = Create(new[]
        {
            "3m " + Junk13,
            "1m 2m 4m 5m 9p 9s E S W N Wh Rd Gr",
            Junk13,
            Junk13,
        }, 0, TurnPhase.Discard);
        Discard3m(round);

        round.SubmitReaction(1, Reaction.Chi(K("4m"), K("5m")));

        var meld = Assert.Single(round.Players[1].Melds);
        Assert.Equal(MeldKind.Chi, meld.Kind);
        Assert.True(meld.IsOpen);
        Assert.Equal(0, meld.FromSeat);
        Assert.Equal(new[] { K("3m"), K("4m"), K("5m") }, meld.Tiles.Select(t => t.Kind));
        Assert.Equal(11, round.Players[1].Hand.Count);
        Assert.False(round.Players[1].IsHandClosed);
        Assert.True(round.Players[0].Discards[0].Called);
        Assert.Equal(1, round.CurrentSeat);
        Assert.Equal(TurnPhase.Discard, round.Phase);
        Assert.Null(round.Players[1].LastDraw);
    }

    [Fact]
    public void Pon_FromAnyPlayer_SkipsPlayersInBetween()
    {
        var round = Create(new[] { "3m " + Junk13, Junk13, "3m 3m " + Junk11, Junk13 }, 0, TurnPhase.Discard);
        Discard3m(round);

        Assert.Equal(new[] { 2 }, round.PendingReactions.Keys);
        Assert.True(round.GetReactionOptions(2).CanPon);
        Assert.False(round.GetReactionOptions(2).CanKan);

        round.SubmitReaction(2, Reaction.Pon);

        var meld = Assert.Single(round.Players[2].Melds);
        Assert.Equal(MeldKind.Pon, meld.Kind);
        Assert.Equal(3, meld.Tiles.Count);
        Assert.Equal(11, round.Players[2].Hand.Count);
        Assert.Equal(2, round.CurrentSeat);
        Assert.Equal(TurnPhase.Discard, round.Phase);
    }

    [Fact]
    public void OpenKan_RevealsDora_DrawsFromDeadWall_AndClaimerDiscards()
    {
        var round = Create(new[] { "3m " + Junk13, Junk13, Junk13, "3m 3m 3m " + Junk10 }, 0, TurnPhase.Discard);
        Discard3m(round);

        Assert.True(round.GetReactionOptions(3).CanKan);
        Assert.True(round.GetReactionOptions(3).CanPon);
        round.SubmitReaction(3, Reaction.Kan);

        var meld = Assert.Single(round.Players[3].Melds);
        Assert.Equal(MeldKind.Kan, meld.Kind);
        Assert.Equal(4, meld.Tiles.Count);
        Assert.Equal(11, round.Players[3].Hand.Count);
        Assert.NotNull(round.Players[3].LastDraw);
        Assert.Equal(2, round.Wall.RevealedDoraCount);
        Assert.Equal(1, round.Wall.RinshanDrawn);
        Assert.Equal(3, round.CurrentSeat);
        Assert.Equal(TurnPhase.Discard, round.Phase);
    }

    [Fact]
    public void Pon_HasPriorityOverChi_RegardlessOfAnswerOrder()
    {
        var round = Create(ChiAndPonTable(), 0, TurnPhase.Discard);
        Discard3m(round);
        Assert.Equal(new[] { 1, 2 }, round.PendingReactions.Keys.OrderBy(s => s));

        round.SubmitReaction(1, Reaction.Chi(K("1m"), K("2m")));
        Assert.Equal(TurnPhase.Reaction, round.Phase);
        round.SubmitReaction(2, Reaction.Pon);

        Assert.Empty(round.Players[1].Melds);
        Assert.Single(round.Players[2].Melds);
        Assert.Equal(2, round.CurrentSeat);
    }

    [Fact]
    public void Ron_HasPriorityOverPon()
    {
        var round = Create(ChiAndPonTable(), 0, TurnPhase.Discard);
        round.RonEvaluator = (_, seat) => seat == 1;
        var tile = Discard3m(round);

        round.SubmitReaction(2, Reaction.Pon);
        round.SubmitReaction(1, Reaction.Ron);

        Assert.True(round.IsEnded);
        Assert.Equal(RoundOutcome.Win, round.Result!.Outcome);
        Assert.Equal(1, round.Result.WinnerSeat);
        Assert.Equal(0, round.Result.FromSeat);
        Assert.Equal(tile, round.Result.WinningTile);
        Assert.Empty(round.Players[2].Melds);
    }

    [Fact]
    public void TwoBotsWithRon_WinnerIsRandom_ButAlwaysOneOfThem()
    {
        var winners = new HashSet<int>();
        for (var seed = 1; seed <= 40; seed++)
        {
            var round = Create(new[] { "3m " + Junk13, Junk13, Junk13, Junk13 }, 0, TurnPhase.Discard, seed: seed);
            round.RonEvaluator = (_, seat) => seat is 1 or 2;
            Discard3m(round);
            round.SubmitReaction(1, Reaction.Ron);
            round.SubmitReaction(2, Reaction.Ron);

            winners.Add(round.Result!.WinnerSeat!.Value);
        }

        Assert.Equal(new[] { 1, 2 }, winners.OrderBy(s => s));
    }

    [Fact]
    public void HumanAndBotWithRon_HumanWinsIfHeAnswers_ElseBotTakesIt()
    {
        var kinds = new[] { PlayerKind.Bot, PlayerKind.Bot, PlayerKind.Human, PlayerKind.Bot };

        var answered = Create(new[] { "3m " + Junk13, Junk13, Junk13, Junk13 }, 0, TurnPhase.Discard, kinds: kinds);
        answered.RonEvaluator = (_, seat) => seat is 1 or 2;
        Discard3m(answered);
        answered.SubmitReaction(1, Reaction.Ron);
        answered.SubmitReaction(2, Reaction.Ron);
        Assert.Equal(2, answered.Result!.WinnerSeat);

        var timedOut = Create(new[] { "3m " + Junk13, Junk13, Junk13, Junk13 }, 0, TurnPhase.Discard, kinds: kinds);
        timedOut.RonEvaluator = (_, seat) => seat is 1 or 2;
        Discard3m(timedOut);
        timedOut.SubmitReaction(1, Reaction.Ron);
        Assert.Equal(TurnPhase.Reaction, timedOut.Phase);
        timedOut.ResolveReactions(); // закінчились 3 секунди: гравець не встиг
        Assert.Equal(1, timedOut.Result!.WinnerSeat);
    }

    [Fact]
    public void ResolveReactions_WithoutAnswers_MeansEveryonePasses()
    {
        var round = Create(ChiAndPonTable(), 0, TurnPhase.Discard);
        Discard3m(round);

        round.ResolveReactions();

        Assert.Equal(TurnPhase.Draw, round.Phase);
        Assert.Equal(1, round.CurrentSeat);
        Assert.Empty(round.Players[1].Melds);
        Assert.Empty(round.Players[2].Melds);
        Assert.False(round.Players[0].Discards[0].Called);
    }

    [Fact]
    public void InvalidReactions_Throw()
    {
        var round = Create(ChiAndPonTable(), 0, TurnPhase.Discard);
        Assert.Throws<InvalidOperationException>(() => round.SubmitReaction(1, Reaction.Pass));
        Discard3m(round);

        Assert.Throws<ArgumentException>(() => round.SubmitReaction(1, Reaction.Pon));
        Assert.Throws<ArgumentException>(() => round.SubmitReaction(1, Reaction.Chi(K("1m"), K("5m"))));
        Assert.Throws<ArgumentException>(() => round.SubmitReaction(1, Reaction.Ron));
        Assert.Throws<ArgumentException>(() => round.SubmitReaction(3, Reaction.Pass));
        Assert.Throws<ArgumentException>(() => round.SubmitReaction(2, Reaction.Kan));

        round.SubmitReaction(1, Reaction.Pass);
        Assert.Throws<InvalidOperationException>(() => round.SubmitReaction(1, Reaction.Pass));
    }

    [Fact]
    public void ClosedKan_KeepsHandClosed_RevealsDora_AndDrawsReplacement()
    {
        var round = Create(
            new[] { "5p 5p 5p 5p 1m 9m 1p 9p 1s 9s E S W N", Junk13, Junk13, Junk13 },
            0, TurnPhase.Discard, drawn: true);

        Assert.Equal(new[] { K("5p") }, round.ClosedKanOptions());
        round.DeclareClosedKan(K("5p"));

        var meld = Assert.Single(round.Players[0].Melds);
        Assert.Equal(MeldKind.Kan, meld.Kind);
        Assert.False(meld.IsOpen);
        Assert.True(round.Players[0].IsHandClosed);
        Assert.Equal(11, round.Players[0].Hand.Count);
        Assert.Equal(2, round.Wall.RevealedDoraCount);
        Assert.Equal(TurnPhase.Discard, round.Phase);
        Assert.Equal(0, round.CurrentSeat);
    }

    [Fact]
    public void ClosedKan_NotAllowed_WithoutDrawingThisTurn()
    {
        var round = Create(
            new[] { "5p 5p 5p 5p 1m 9m 1p 9p 1s 9s E S W N", Junk13, Junk13, Junk13 },
            0, TurnPhase.Discard, drawn: false);

        Assert.Empty(round.ClosedKanOptions());
        Assert.Throws<InvalidOperationException>(() => round.DeclareClosedKan(K("5p")));
    }

    [Fact]
    public void AddedKan_UpgradesPonToKan_AndKeepsItOpen()
    {
        var round = Create(
            new[] { "1m 9m 1p 9p 1s 9s E S W N 3m", Junk13, Junk13, Junk13 },
            0, TurnPhase.Discard, drawn: true);
        var pon = new Meld(MeldKind.Pon, new[] { new Tile(K("3m"), 1), new Tile(K("3m"), 2), new Tile(K("3m"), 3) }, true, 3);
        round.Players[0].AddMeld(pon);

        Assert.Equal(new[] { K("3m") }, round.AddedKanOptions());
        round.DeclareAddedKan(K("3m"));

        var meld = Assert.Single(round.Players[0].Melds);
        Assert.Equal(MeldKind.Kan, meld.Kind);
        Assert.True(meld.IsOpen);
        Assert.Equal(4, meld.Tiles.Count);
        Assert.Equal(11, round.Players[0].Hand.Count);
        Assert.Equal(2, round.Wall.RevealedDoraCount);
    }

    [Fact]
    public void NoCalls_AfterLastWallTile_ButRonStillPossible()
    {
        var hands = new[] { "3m " + Junk13, Junk13, "3m 3m " + Junk11, Junk13 };

        var noRon = Create(hands, 0, TurnPhase.Discard);
        while (!noRon.Wall.IsExhausted)
        {
            noRon.Wall.DrawLive();
        }

        Discard3m(noRon);
        Assert.True(noRon.IsEnded);
        Assert.Equal(RoundOutcome.ExhaustiveDraw, noRon.Result!.Outcome);

        var withRon = Create(hands, 0, TurnPhase.Discard);
        withRon.RonEvaluator = (_, seat) => seat == 1;
        while (!withRon.Wall.IsExhausted)
        {
            withRon.Wall.DrawLive();
        }

        Discard3m(withRon);
        Assert.Equal(TurnPhase.Reaction, withRon.Phase);
        Assert.False(withRon.GetReactionOptions(2).Any);
        withRon.SubmitReaction(1, Reaction.Pass);
        Assert.Equal(RoundOutcome.ExhaustiveDraw, withRon.Result!.Outcome);
    }

    [Fact]
    public void Kan_NotAvailable_AfterFourKans()
    {
        var round = Create(new[] { "3m " + Junk13, Junk13, Junk13, "3m 3m 3m " + Junk10 }, 0, TurnPhase.Discard);
        for (var i = 0; i < 4; i++)
        {
            round.Wall.DrawRinshan();
        }

        Discard3m(round);

        Assert.Equal(new[] { 3 }, round.PendingReactions.Keys);
        Assert.True(round.GetReactionOptions(3).CanPon);
        Assert.False(round.GetReactionOptions(3).CanKan);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void RandomPlay_KeepsAllTilesAccountedFor_AndAlwaysFinishes(int seed)
    {
        var random = new Random(seed);
        var match = new Match(new GameSettings { Seed = seed });
        var round = match.StartRound();
        var steps = 0;

        while (!round.IsEnded)
        {
            Assert.True(steps++ < 2000, "Раунд не завершується.");
            switch (round.Phase)
            {
                case TurnPhase.Draw:
                    round.Draw();
                    break;
                case TurnPhase.Discard:
                    var closed = round.ClosedKanOptions();
                    var added = round.AddedKanOptions();
                    if (closed.Count > 0 && random.Next(2) == 0)
                    {
                        round.DeclareClosedKan(closed[0]);
                    }
                    else if (added.Count > 0 && random.Next(2) == 0)
                    {
                        round.DeclareAddedKan(added[0]);
                    }
                    else
                    {
                        var hand = round.CurrentPlayer.Hand;
                        round.DiscardTile(hand[random.Next(hand.Count)]);
                    }

                    break;
                case TurnPhase.Reaction:
                    foreach (var (seat, options) in round.PendingReactions.ToList())
                    {
                        var choices = new List<Reaction> { Reaction.Pass, Reaction.Pass };
                        choices.AddRange(options.Chi.Select(o => Reaction.Chi(o.A, o.B)));
                        if (options.CanPon)
                        {
                            choices.Add(Reaction.Pon);
                        }

                        if (options.CanKan)
                        {
                            choices.Add(Reaction.Kan);
                        }

                        if (round.Phase == TurnPhase.Reaction)
                        {
                            round.SubmitReaction(seat, choices[random.Next(choices.Count)]);
                        }
                    }

                    break;
            }

            CheckAllTilesAccountedFor(round);
        }

        Assert.Equal(RoundOutcome.ExhaustiveDraw, round.Result!.Outcome);
    }

    private static void CheckAllTilesAccountedFor(Round round)
    {
        var ids = new List<int>();
        foreach (var player in round.Players)
        {
            ids.AddRange(player.Hand.Select(t => t.Id));
            ids.AddRange(player.Melds.SelectMany(m => m.Tiles).Select(t => t.Id));
            ids.AddRange(player.Discards.Where(d => !d.Called).Select(d => d.Tile.Id));
        }

        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(Tile.Count, ids.Count + round.Wall.RemainingLive + Wall.DeadWallSize);
    }
}
