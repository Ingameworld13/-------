using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>По одному тесту на яку, для яких немає прямої перевірки за назвою.</summary>
public class YakuCoverageTests
{
    private static TileKind K(string text) => TileKind.Parse(text);

    private static List<Tile> Tiles(string hand)
    {
        var copies = new int[TileKind.Count];
        return TileKind.ParseMany(hand).Select(k => new Tile(k, copies[k.Index]++)).ToList();
    }

    private static Meld ClosedKan(string kind) =>
        new(MeldKind.Kan, Enumerable.Range(0, 4).Select(i => new Tile(K(kind), i)).ToList(), IsOpen: false);

    /// <summary>Гравець (південь) у раунді сходу, Рон за замовчуванням.</summary>
    private static WinContext Make(string concealed, string winning, bool tsumo = false, params Meld[] melds)
    {
        var tiles = Tiles(concealed);
        return new WinContext
        {
            ConcealedTiles = tiles,
            Melds = melds,
            WinningTile = tiles.Last(t => t.Kind == K(winning)),
            IsTsumo = tsumo,
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
        };
    }

    private static bool Has(WinScore score, string prefix) => score.Yaku.Any(y => y.Name.StartsWith(prefix));

    private static WinScore Eval(WinContext context)
    {
        var score = ScoreCalculator.Evaluate(context);
        Assert.NotNull(score);
        return score!;
    }

    private const string Plain = "123m 456m 789m 123p 11s";

    // ----- ятьюмани -----

    [Fact]
    public void AllHonors_FourWinds_IsTsuuiisou_Daisuushii_AndFourConcealedTriplets()
    {
        var score = Eval(Make("E E E S S S W W W N N N Wh Wh", "Wh"));

        Assert.True(Has(score, "Цуїсо"));
        Assert.True(Has(score, "Дайсусі"));
        Assert.True(Has(score, "Сууанко"));
        Assert.Equal(2, score.Yaku.First(y => y.Name.StartsWith("Дайсусі")).YakumanCount);
        Assert.True(score.YakumanCount >= 3);
    }

    [Fact]
    public void ThreeWindTriplets_AndWindPair_IsShousuushii_NotDaisuushii()
    {
        var score = Eval(Make("E E E S S S W W W N N 123m", "1m"));

        Assert.True(Has(score, "Сьосусі"));
        Assert.False(Has(score, "Дайсусі"));
        Assert.Equal(LimitKind.Yakuman, score.Limit);
    }

    [Fact]
    public void OnlyGreenTiles_IsRyuuiisou()
    {
        var score = Eval(Make("234s 234s 666s 88s Gr Gr Gr", "8s"));

        Assert.True(Has(score, "Рюїсо"));
        Assert.Equal(LimitKind.Yakuman, score.Limit);
    }

    [Fact]
    public void OnlyTerminals_IsChinroutou()
    {
        var score = Eval(Make("111m 999m 111p 999p 11s", "1s"));

        Assert.True(Has(score, "Чінроуто"));
        Assert.Equal(LimitKind.Yakuman, score.Limit);
    }

    [Fact]
    public void FourKans_IsSuukantsu()
    {
        var melds = new[] { ClosedKan("2m"), ClosedKan("3p"), ClosedKan("5s"), ClosedKan("7m") };

        var score = Eval(Make("9p 9p", "9p", tsumo: false, melds));

        Assert.True(Has(score, "Сууканцу"));
        Assert.Equal(LimitKind.Yakuman, score.Limit);
    }

    // ----- звичайні яку -----

    [Fact]
    public void ThreeSameTripletsInThreeSuits_WithOpenShanpon_IsToitoi_Sananko_SanshokuDoukou()
    {
        // Рон на «7m» добудовує трійку 777m — вона відкрита, тож закритих трійок три
        var score = Eval(Make("222m 222p 222s 777m 11p", "7m"));

        Assert.True(Has(score, "Тойтой"));
        Assert.True(Has(score, "Саннанко"));
        Assert.True(Has(score, "Саншоку докоу"));
        Assert.Equal(6, score.Han);
        Assert.Equal(LimitKind.Haneman, score.Limit);
    }

    [Fact]
    public void ThreeKans_IsSankantsu()
    {
        var melds = new[] { ClosedKan("2m"), ClosedKan("4p"), ClosedKan("6s") };

        var score = Eval(Make("123m 99s", "3m", tsumo: false, melds));

        Assert.True(Has(score, "Санканцу"));
    }

    [Fact]
    public void TwoIdenticalSequences_IsIipeikou()
    {
        var score = Eval(Make("223344m 678p 456s 99p", "6p"));

        Assert.True(Has(score, "Іпейко"));
        Assert.False(Has(score, "Рянпейко"));
    }

    [Fact]
    public void ClosedTsumo_GivesMenzenTsumo()
    {
        Assert.True(Has(Eval(Make(Plain, "1s", tsumo: true)), "Мен-цумо"));
    }

    [Fact]
    public void RiichiDoubleRiichiAndIppatsu_AreRecognised()
    {
        var riichi = Eval(Make(Plain, "1s") with { IsRiichi = true });
        Assert.True(Has(riichi, "Риити"));
        Assert.False(Has(riichi, "Дабл-риити"));
        Assert.False(Has(riichi, "Іпацу"));

        var ippatsu = Eval(Make(Plain, "1s") with { IsRiichi = true, IsIppatsu = true });
        Assert.True(Has(ippatsu, "Риити"));
        Assert.True(Has(ippatsu, "Іпацу"));
        Assert.Equal(riichi.Han + 1, ippatsu.Han);

        var dbl = Eval(Make(Plain, "1s") with { IsRiichi = true, IsDoubleRiichi = true });
        Assert.True(Has(dbl, "Дабл-риити"));
        Assert.False(dbl.Yaku.Any(y => y.Name == "Риити"));
        Assert.Equal(riichi.Han + 1, dbl.Han);
    }

    [Fact]
    public void LastTileAndKanSituations_AddOneHanEach()
    {
        Assert.True(Has(Eval(Make(Plain, "1s", tsumo: true) with { IsHaitei = true }), "Хайтей"));
        Assert.True(Has(Eval(Make(Plain, "1s") with { IsHoutei = true }), "Хоутей"));
        Assert.True(Has(Eval(Make(Plain, "1s", tsumo: true) with { IsRinshan = true }), "Ринсян"));
    }

    [Fact]
    public void SingleSuit_IsChinitsu_NotHonitsu()
    {
        var score = Eval(Make("123m 123m 456m 789m 99m", "9m"));

        Assert.True(Has(score, "Чиніцу"));
        Assert.False(Has(score, "Хоніцу"));
    }

    [Fact]
    public void SevenPairsInOneSuit_AddsChinitsu()
    {
        var score = Eval(Make("11m 22m 33m 44m 55m 77m 99m", "9m"));

        Assert.True(Has(score, "Сім пар"));
        Assert.True(Has(score, "Чиніцу"));
        Assert.Equal(8, score.Han);
        Assert.Equal(LimitKind.Baiman, score.Limit);
        Assert.Equal(25, score.Fu);
    }
}
