using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Дора, ура-дора, червоні п'ятірки та налаштування куітан/акадора.</summary>
public class DoraSettingsTests
{
    private static TileKind K(string text) => TileKind.Parse(text);

    private static List<Tile> Tiles(string hand, params string[] redKinds)
    {
        var copies = new int[TileKind.Count];
        return TileKind.ParseMany(hand)
            .Select(k =>
            {
                var copy = copies[k.Index]++;
                return new Tile(k, copy, isRed: copy == 0 && redKinds.Contains(k.ToString()));
            })
            .ToList();
    }

    private const string Hand = "234m 456m 345p 678s 99s"; // Пінфу при очікуванні «4m»

    private static WinContext Make(
        bool tsumo = false, bool riichi = false, bool doubleRiichi = false,
        string[]? dora = null, string[]? ura = null, string[]? red = null)
    {
        var tiles = Tiles(Hand, red ?? Array.Empty<string>());
        return new WinContext
        {
            ConcealedTiles = tiles,
            WinningTile = tiles.Last(t => t.Kind == K("4m")),
            IsTsumo = tsumo,
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
            IsRiichi = riichi,
            IsDoubleRiichi = doubleRiichi,
            DoraKinds = (dora ?? Array.Empty<string>()).Select(K).ToList(),
            UraDoraKinds = (ura ?? Array.Empty<string>()).Select(K).ToList(),
        };
    }

    // ----- дора -----

    [Fact]
    public void Dora_IsCountedPerIndicator_AndIncludesMeldedTiles()
    {
        // дві «4m» у руці; індикатор «4m» двічі → 4 дори
        var twice = ScoreCalculator.Evaluate(Make(riichi: true, dora: new[] { "4m", "4m" }))!;
        Assert.Equal(4, twice.DoraCount);

        // тайли у злитті теж рахуються: відкритий Пон «5p» з дорою «5p» = 3
        var tiles = Tiles("234m 567m 678s 44s");
        var pon = new Meld(MeldKind.Pon, Tiles("5p 5p 5p"), IsOpen: true, FromSeat: 0);
        var open = ScoreCalculator.Evaluate(new WinContext
        {
            ConcealedTiles = tiles,
            Melds = new[] { pon },
            WinningTile = tiles.Last(t => t.Kind == K("2m")),
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
            DoraKinds = new[] { K("5p") },
        })!;
        Assert.Equal(3, open.DoraCount);
        Assert.Equal(4, open.Han); // тільки прості (1) + 3 дори
    }

    // ----- ура-дора -----

    [Fact]
    public void UraDora_CountsOnlyWithRiichiOrDoubleRiichi()
    {
        var withRiichi = ScoreCalculator.Evaluate(Make(riichi: true, ura: new[] { "9s" }))!;
        Assert.Equal(2, withRiichi.UraDoraCount);

        var withDouble = ScoreCalculator.Evaluate(Make(doubleRiichi: true, ura: new[] { "9s" }))!;
        Assert.Equal(2, withDouble.UraDoraCount);

        var noRiichi = ScoreCalculator.Evaluate(Make(tsumo: true, ura: new[] { "9s" }))!;
        Assert.Equal(0, noRiichi.UraDoraCount);
        Assert.Equal(noRiichi.Han, noRiichi.Yaku.Sum(y => y.Han)); // ура не додала ханів
    }

    // ----- червоні п'ятірки -----

    [Fact]
    public void RedFives_AddOneHanEach_EvenWhenAlsoDora()
    {
        var plain = ScoreCalculator.Evaluate(Make(riichi: true))!;
        var red = ScoreCalculator.Evaluate(Make(riichi: true, red: new[] { "5m", "5p" }))!;
        Assert.Equal(0, plain.RedFiveCount);
        Assert.Equal(2, red.RedFiveCount);
        Assert.Equal(plain.Han + 2, red.Han);

        var redAndDora = ScoreCalculator.Evaluate(Make(riichi: true, dora: new[] { "5p" }, red: new[] { "5p" }))!;
        Assert.Equal(1, redAndDora.DoraCount);
        Assert.Equal(1, redAndDora.RedFiveCount);
        Assert.Equal(plain.Han + 2, redAndDora.Han);
    }

    [Fact]
    public void DoraAndRedFives_AloneDoNotMakeAWin()
    {
                // закрита рука без яку: канчан, не Пінфу і не Танъяо
        var tiles = Tiles("123m 456m 789p 234s 99s", "5m");
        var context = new WinContext
        {
            ConcealedTiles = tiles,
            WinningTile = tiles.Last(t => t.Kind == K("3s")),
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
            DoraKinds = new[] { K("4m") },
        };

        Assert.Null(ScoreCalculator.Evaluate(context)); // Рон без яку
    }

    // ----- налаштування -----

    [Fact]
    public void KuitanSetting_ReachesTheRound()
    {
        Assert.True(new Match(new GameSettings { Seed = 1 }).StartRound().Kuitan);
        Assert.False(new Match(new GameSettings { Seed = 1, Kuitan = false }).StartRound().Kuitan);
    }

    [Fact]
    public void RedFivesSetting_PutsRedTilesInTheWall_OnlyWhenEnabled()
    {
        static int RedInHands(GameSettings settings)
        {
            var round = new Match(settings).StartRound();
            return round.Players.SelectMany(p => p.Hand).Count(t => t.IsRed);
        }

        var withRed = Enumerable.Range(1, 30).Sum(seed => RedInHands(new GameSettings { Seed = seed, RedFives = true }));
        var without = Enumerable.Range(1, 30).Sum(seed => RedInHands(new GameSettings { Seed = seed, RedFives = false }));

        Assert.True(withRed > 0);
        Assert.Equal(0, without);
    }

    [Fact]
    public void RedFive_IsKept_WhenCallingPonWithOtherFives()
    {
        // при Поні беруться звичайні п'ятірки раніше за червону
        var players = Enumerable.Range(0, 4).Select(i => new Player(i, $"P{i}", PlayerKind.Bot, 25000)).ToList();
        var hand = new[] { new Tile(K("5p"), 0, isRed: true), new Tile(K("5p"), 1), new Tile(K("5p"), 2) };
        foreach (var tile in hand)
        {
            players[2].Receive(tile, isDraw: false);
        }

        var round = new Round(players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        players[0].Receive(new Tile(K("5p"), 3), isDraw: true);
        round.StartFromPreparedHands(0, TurnPhase.Discard);
        round.RonEvaluator = (_, _) => false;

        round.DiscardTile(players[0].Hand.Single());
        round.SubmitReaction(2, Reaction.Pon);

        var meld = Assert.Single(players[2].Melds);
        Assert.DoesNotContain(meld.Tiles, t => t.IsRed);                                 // у злиття пішли звичайні п'ятірки
        Assert.Contains(players[2].Hand, t => t.IsRed);                                    // червона лишилась у руці
    }
}
