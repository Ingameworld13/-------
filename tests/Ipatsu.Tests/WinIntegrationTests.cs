using Ipatsu.Core;

namespace Ipatsu.Tests;

public class WinIntegrationTests
{
    private const string JunkB = "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3p";
    private const string JunkF = "9m 1p E S W N Wh Rd Gr 4s 7s 3p 3m";
    private const string Tenpai13 = "123456789m 123p 5s"; // чекає на 5s (танкі)

    private static TileKind K(string text) => TileKind.Parse(text);

    /// <summary>Сід, за якого дора не збігається з жодною кісткою руки (щоб хани були передбачуваними).</summary>
    private static int SeedWithoutDoraIn(string hand)
    {
        var kinds = TileKind.ParseMany(hand).ToHashSet();
        for (var seed = 1; ; seed++)
        {
            if (!Wall.CreateShuffled(seed).DoraKinds.Any(kinds.Contains))
            {
                return seed;
            }
        }
    }

    private static Round Create(
        string[] hands, int currentSeat = 0, bool drawn = false, int seed = 1, bool earlyDiscardForSeat0 = false)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"P{i}", PlayerKind.Bot, 25000))
            .ToList();
        var copies = new int[TileKind.Count];
        for (var seat = 0; seat < 4; seat++)
        {
            if (seat == 0 && earlyDiscardForSeat0)
            {
                var early = new Tile(K("E"), 3);
                players[0].Receive(early, isDraw: false);
                players[0].DiscardFromHand(early);
            }

            var list = TileKind.ParseMany(hands[seat]);
            for (var i = 0; i < list.Count; i++)
            {
                var tile = new Tile(list[i], copies[list[i].Index]++);
                players[seat].Receive(tile, isDraw: drawn && seat == currentSeat && i == list.Count - 1);
            }
        }

        var round = new Round(players, Wall.CreateShuffled(seed), 0, TileKind.East, new Random(seed));
        round.StartFromPreparedHands(currentSeat, TurnPhase.Discard);
        return round;
    }

    private static void SetSticks(Round round, int sticks) =>
        typeof(Round).GetProperty(nameof(Round.RiichiSticks))!.SetValue(round, sticks);

    // ----- Цумо -----

    [Fact]
    public void Tsumo_EndsRound_AndAllThreePayTheDealer()
    {
        var hand = "123456789m 123p 5s 5s";
        var round = Create(new[] { hand, JunkB, JunkB, JunkB }, drawn: true,
            seed: SeedWithoutDoraIn(hand), earlyDiscardForSeat0: true);

        Assert.True(round.CanTsumo());
        var score = round.DeclareTsumo();

        Assert.Equal(3, score.Han); // ітцу 2 + мен-цумо 1
        Assert.Equal(30, score.Fu);
        Assert.True(round.IsEnded);
        Assert.Equal(RoundOutcome.Win, round.Result!.Outcome);
        Assert.Equal(0, round.Result.WinnerSeat);
        Assert.Null(round.Result.FromSeat);
        Assert.Equal(new[] { 6000, -2000, -2000, -2000 }, round.Result.PointDeltas);
    }

    [Fact]
    public void Tsumo_Impossible_WithoutAWinningHand()
    {
        var round = Create(new[] { "9m 1p E S W N Wh Rd Gr 4s 7s 3p 3m 9p", JunkB, JunkB, JunkB }, drawn: true);

        Assert.False(round.CanTsumo());
        Assert.Throws<InvalidOperationException>(() => round.DeclareTsumo());
    }

    [Fact]
    public void FirstDraw_Win_IsTenhou_ForDealer_AndChiihou_ForOthers()
    {
        var hand = "123456789m 123p 5s 5s";

        var tenhou = Create(new[] { hand, JunkB, JunkB, JunkB }, drawn: true, seed: SeedWithoutDoraIn(hand));
        Assert.Equal(1, tenhou.DeclareTsumo().YakumanCount);

        var chiihou = Create(new[] { JunkB, hand, JunkB, JunkB }, currentSeat: 1, drawn: true, seed: SeedWithoutDoraIn(hand));
        var score = chiihou.DeclareTsumo();
        Assert.Equal(1, score.YakumanCount);
        Assert.Contains(score.Yaku, y => y.Name.StartsWith("Чіхо"));
    }

    // ----- Рон -----

    private static Round RonRound(int seed = 1, string seat1 = Tenpai13) =>
        Create(new[] { "5s " + JunkB, seat1, JunkB, JunkB }, seed: seed);

    private static void DiscardFive(Round round) =>
        round.DiscardTile(round.Players[0].Hand.First(t => t.Kind == K("5s")));

    [Fact]
    public void Ron_IsOfferedAndPaidByTheDiscarder()
    {
        var round = RonRound(SeedWithoutDoraIn(Tenpai13));

        DiscardFive(round);

        Assert.Equal(TurnPhase.Reaction, round.Phase);
        Assert.True(round.GetReactionOptions(1).CanRon);
        round.SubmitReaction(1, Reaction.Ron);

        Assert.True(round.IsEnded);
        var result = round.Result!;
        Assert.Equal(1, result.WinnerSeat);
        Assert.Equal(0, result.FromSeat);
        Assert.Equal(2, result.Score!.Han); // ітцу 2
        Assert.Equal(40, result.Score.Fu); // 20 + 10 + 2 (танкі) = 32 → 40
        Assert.Equal(new[] { -2600, 2600, 0, 0 }, result.PointDeltas);
    }

    [Fact]
    public void Winner_TakesTheRiichiSticksOnTheTable()
    {
        var round = RonRound(SeedWithoutDoraIn(Tenpai13));
        SetSticks(round, 2);

        DiscardFive(round);
        round.SubmitReaction(1, Reaction.Ron);

        Assert.Equal(new[] { -2600, 4600, 0, 0 }, round.Result!.PointDeltas);
    }

    [Fact]
    public void NoRon_WithoutYaku_UntilRiichi()
    {
        // 234m 456p 789s + 13s + 99p: чекає на 2s, але без жодного яку
        string[] hands = { "2s " + JunkF, "234m 456p 789s 13s 99p", JunkF, JunkF };

        var plain = Create(hands);
        plain.DiscardTile(plain.Players[0].Hand.First(t => t.Kind == K("2s")));
        Assert.False(plain.GetReactionOptions(1).CanRon);

        var riichi = Create(hands);
        riichi.Players[1].IsRiichi = true;
        riichi.DiscardTile(riichi.Players[0].Hand.First(t => t.Kind == K("2s")));
        Assert.True(riichi.GetReactionOptions(1).CanRon);
    }

    [Fact]
    public void PassingARon_BlocksRonUntilYourNextTurn()
    {
        var round = RonRound(SeedWithoutDoraIn(Tenpai13));
        DiscardFive(round);

        round.SubmitReaction(1, Reaction.Pass);

        Assert.True(round.Players[1].TemporaryFuriten);
        Assert.Equal(1, round.CurrentSeat);
        round.Draw();
        Assert.False(round.Players[1].TemporaryFuriten);
    }

    [Fact]
    public void PassedRon_CannotBeClaimedOnASecondDiscard()
    {
        // гравець 2 чекає на 5s, пасує на скид гравця 0, а потім гравець 1 теж скидає 5s
        string[] hands = { "5s " + JunkB, "5s 4s 7s 9m 9p E S W N Wh Rd Gr 3p", Tenpai13, JunkB };
        var round = Create(hands, seed: SeedWithoutDoraIn(Tenpai13));
        DiscardFive(round);
        Assert.True(round.GetReactionOptions(2).CanRon);

        round.SubmitReaction(1, Reaction.Pass);
        round.SubmitReaction(2, Reaction.Pass);
        round.Draw();
        round.DiscardTile(round.Players[1].Hand.First(t => t.Kind == K("5s")));

        Assert.False(round.GetReactionOptions(2).CanRon);
    }

    // ----- Нічия -----

    private static Round DrawRound(params bool[] tenpai)
    {
        const string Ready1 = "123456789m 123p 5s";
        const string Ready2 = "123456789s 123m 5p";
        const string Ready3 = "123456789p 123s 5m";
        const string Ready0 = "123456789m 123s 5p";
        var hands = new[]
        {
            tenpai[0] ? Ready0 : JunkB,
            tenpai[1] ? Ready1 : JunkB,
            tenpai[2] ? Ready2 : JunkB,
            tenpai[3] ? Ready3 : JunkB,
        };
        var round = Create(hands);
        round.EndWithExhaustiveDraw();
        return round;
    }

    [Fact]
    public void ExhaustiveDraw_TenpaiPlayersAreCompensated()
    {
        Assert.Equal(new[] { -1000, 3000, -1000, -1000 }, DrawRound(false, true, false, false).Result!.PointDeltas);
        Assert.Equal(new[] { -1500, 1500, 1500, -1500 }, DrawRound(false, true, true, false).Result!.PointDeltas);
        Assert.Equal(new[] { -3000, 1000, 1000, 1000 }, DrawRound(false, true, true, true).Result!.PointDeltas);
        Assert.Equal(new[] { 0, 0, 0, 0 }, DrawRound(false, false, false, false).Result!.PointDeltas);
        Assert.Equal(new[] { 0, 0, 0, 0 }, DrawRound(true, true, true, true).Result!.PointDeltas);
    }

    // ----- Партія -----

    [Fact]
    public void Match_AppliesWinPayments_AndPassesTheDealerRole()
    {
        var match = new Match(new GameSettings { Seed = 7 });
        var round = match.StartRound();
        var score = new WinScore(
            WinShape.Standard, new[] { new YakuEntry("Риити", 1) }, 0, 0, 0, 4, 30, 0, LimitKind.None, 1920);

        round.EndWithWin(2, fromSeat: 3, winningTile: round.Players[3].Hand[0], score: score);
        match.FinishRound();

        Assert.Equal(25000 + 7700, match.Players[2].Points);
        Assert.Equal(25000 - 7700, match.Players[3].Points);
        Assert.Equal(25000, match.Players[0].Points);
        Assert.Equal(1, match.DealerSeat);
    }

    [Fact]
    public void Match_PaysTenpaiCompensation_OnDraw_AndKeepsTheDealer()
    {
        var match = new Match(new GameSettings { Seed = 7 });
        var round = match.StartRound();
        round.EndWithExhaustiveDraw();

        match.FinishRound();

        Assert.Equal(0, match.DealerSeat);
        Assert.Equal(0, match.Players.Sum(p => p.Points) - (4 * 25000));
    }
}
