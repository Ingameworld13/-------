using Ipatsu.Core;

namespace Ipatsu.Tests;

public class ScoreCalculatorTests
{
    private static TileKind K(string text) => TileKind.Parse(text);

    private static List<Tile> Tiles(string hand, params string[] redKinds)
    {
        var copies = new int[TileKind.Count];
        var list = new List<Tile>();
        foreach (var kind in TileKind.ParseMany(hand))
        {
            var copy = copies[kind.Index]++;
            var red = copy == 0 && redKinds.Contains(kind.ToString());
            list.Add(new Tile(kind, copy, red));
        }

        return list;
    }

    private static Meld M(MeldKind kind, string tiles, bool open = true) =>
        new(kind, TileKind.ParseMany(tiles).Select((k, i) => new Tile(k, i % 4)).ToList(), open, open ? 0 : null);

    /// <summary>Гравець (південь) у раунді сходу; приховані кістки включають виграшну кістку.</summary>
    private static WinContext Ctx(
        string concealed, string winning, bool tsumo = false, IReadOnlyList<Meld>? melds = null, string[]? red = null)
    {
        var tiles = Tiles(concealed, red ?? Array.Empty<string>());
        return new WinContext
        {
            ConcealedTiles = tiles,
            Melds = melds ?? Array.Empty<Meld>(),
            WinningTile = tiles.Last(t => t.Kind == K(winning)),
            IsTsumo = tsumo,
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
        };
    }

    private static bool Has(WinScore score, string name) => score.Yaku.Any(y => y.Name.StartsWith(name));

    private static int HanOf(WinScore score, string name) => score.Yaku.Single(y => y.Name.StartsWith(name)).Han;

    private const string Straight = "123456789m 123p 55s";

    // ----- звичайні руки та фу -----

    [Fact]
    public void RiichiPinfuIttsu_Ron_Is4Han30Fu_Pays7700()
    {
        var score = ScoreCalculator.Evaluate(Ctx(Straight, "1p") with { IsRiichi = true })!;

        Assert.Equal(4, score.Han);
        Assert.Equal(30, score.Fu);
        Assert.True(Has(score, "Риити") && Has(score, "Пінфу") && Has(score, "Ітцу"));
        Assert.Equal(2, HanOf(score, "Ітцу"));
        Assert.Equal(1920, score.BasePoints);
        Assert.Equal(7700, score.RonPayment(winnerIsDealer: false));
        Assert.Equal(11600, score.RonPayment(winnerIsDealer: true));
    }

    [Fact]
    public void PinfuTsumo_Is20Fu()
    {
        var score = ScoreCalculator.Evaluate(Ctx(Straight, "1p", tsumo: true) with { IsRiichi = true })!;

        Assert.Equal(20, score.Fu);
        Assert.Equal(5, score.Han); // Риити + мен-цумо + пінфу + ітцу(2)
        Assert.Equal(LimitKind.Mangan, score.Limit);
        Assert.Equal(2000, score.BasePoints);
    }

    [Fact]
    public void TanyaoTsumoTanki_Is2Han30Fu_Pays500_1000()
    {
        var score = ScoreCalculator.Evaluate(Ctx("234m 567m 345p 678s 44s", "4s", tsumo: true))!;

        Assert.Equal(2, score.Han);
        Assert.Equal(30, score.Fu); // 20 + 2 цумо + 2 танкі = 24 → 30
        Assert.Equal(480, score.BasePoints);
        Assert.Equal((1000, 500), score.TsumoPayments(winnerIsDealer: false));
        Assert.Equal((1000, 1000), score.TsumoPayments(winnerIsDealer: true));
    }

    [Fact]
    public void OpenPon_OfDragon_IsYakuhai_Ron1Han30Fu()
    {
        var score = ScoreCalculator.Evaluate(Ctx(
            "123m 456m 789p 55s", "3m", melds: new[] { M(MeldKind.Pon, "Rd Rd Rd") }))!;

        Assert.Equal(1, score.Han);
        Assert.Equal(30, score.Fu); // 20 + 4 відкритий пон дракона + 2 пенчан = 26 → 30
        Assert.Equal(1000, score.RonPayment(false));
    }

    [Fact]
    public void Kuitan_IsASetting()
    {
        var melds = new[] { M(MeldKind.Chi, "234m") };
        var open = Ctx("345m 567p 678s 44p", "7p", melds: melds);

        var allowed = ScoreCalculator.Evaluate(open with { Kuitan = true })!;
        Assert.Equal(1, allowed.Han);
        Assert.Equal(30, allowed.Fu); // відкрита «пінфу»: 20 → 30
        Assert.Null(ScoreCalculator.Evaluate(open with { Kuitan = false }));
    }

    [Fact]
    public void ClosedKan_OfTerminal_Gives32Fu()
    {
        var score = ScoreCalculator.Evaluate(Ctx(
            "123p 456p 789s 22s", "6p", melds: new[] { M(MeldKind.Kan, "9m 9m 9m 9m", open: false) }) with { IsRiichi = true })!;

        Assert.Equal(70, score.Fu); // 20 + 10 закрита рука-Рон + 32
        Assert.Equal(1, score.Han);
        Assert.Equal(2300, score.RonPayment(false));
    }

    [Fact]
    public void TripletCompletedByRon_IsOpen_ForFu_ButNotByTsumo()
    {
        var ron = ScoreCalculator.Evaluate(Ctx("222m 333p 456s 789s 55m", "2m") with { IsRiichi = true })!;
        Assert.Equal(40, ron.Fu); // 20 + 10 + 2 (відкрита проста трійка) + 4 (закрита) = 36 → 40
        Assert.Equal(1300, ron.RonPayment(false));

        var tsumo = ScoreCalculator.Evaluate(Ctx("222m 333p 456s 789s 55m", "2m", tsumo: true) with { IsRiichi = true })!;
        Assert.Equal(30, tsumo.Fu); // 20 + 2 + 4 + 4
    }

    // ----- сім пар, тринадцять сиріт, ятьюмани -----

    [Fact]
    public void SevenPairs_Is2Han25Fu()
    {
        var score = ScoreCalculator.Evaluate(Ctx("11m 33m 55p 77p 99s 22s 44s", "4s"))!;

        Assert.Equal(WinShape.SevenPairs, score.Shape);
        Assert.Equal(25, score.Fu);
        Assert.Equal(2, score.Han);
        Assert.Equal(1600, score.RonPayment(false));
    }

    [Fact]
    public void ThirteenOrphans_IsYakuman()
    {
        var score = ScoreCalculator.Evaluate(Ctx("19m 19p 19s E S W N Wh Rd Gr 1m", "1m"))!;

        Assert.True(score.YakumanCount == 1);
        Assert.Equal(8000, score.BasePoints);
        Assert.Equal(32000, score.RonPayment(false));
        Assert.Equal(48000, score.RonPayment(true));
    }

    [Fact]
    public void FourConcealedTriplets_TsumoIsYakuman_ButRonOnShanponIsNot()
    {
        var tsumo = ScoreCalculator.Evaluate(Ctx("111m 222p 333s E E E 55m", "5m", tsumo: true))!;
        Assert.Equal(1, tsumo.YakumanCount);

        var ron = ScoreCalculator.Evaluate(Ctx("111m 222p 333s E E E 55m", "1m"))!;
        Assert.Equal(0, ron.YakumanCount);
        Assert.True(Has(ron, "Саннанко") && Has(ron, "Тойтой"));
        Assert.Equal(5, ron.Han); // саннанко 2 + тойтой 2 + вітер раунду 1
        Assert.Equal(LimitKind.Mangan, ron.Limit);
    }

    [Fact]
    public void NineGates_AndBigThreeDragons_AreYakuman()
    {
        Assert.Equal(1, ScoreCalculator.Evaluate(Ctx("1112345678999m 4m", "4m"))!.YakumanCount);
        Assert.Equal(1, ScoreCalculator.Evaluate(Ctx("Wh Wh Wh Rd Rd Rd Gr Gr Gr 123m 55p", "5p"))!.YakumanCount);
    }

    // ----- окремі яку -----

    [Fact]
    public void SanshokuDoujun_IsTwoHanClosed_OneHanOpen()
    {
        var closed = ScoreCalculator.Evaluate(Ctx("123m 123p 123s 456m 55p", "5p"))!;
        Assert.Equal(2, HanOf(closed, "Саншоку дзюнь"));

        var open = ScoreCalculator.Evaluate(Ctx("123m 123p 456m 55p", "5p", melds: new[] { M(MeldKind.Chi, "123s") }))!;
        Assert.Equal(1, HanOf(open, "Саншоку дзюнь"));
    }

    [Fact]
    public void Honitsu_Ittsu_AndRoundWindYakuhai_Stack()
    {
        var score = ScoreCalculator.Evaluate(Ctx("123456789m E E E 55m", "5m"))!;

        Assert.Equal(3, HanOf(score, "Хоніцу"));
        Assert.Equal(2, HanOf(score, "Ітцу"));
        Assert.True(Has(score, "Вітер раунду"));
        Assert.False(Has(score, "Вітер гравця")); // гравець на півдні
        Assert.Equal(6, score.Han);
        Assert.Equal(LimitKind.Haneman, score.Limit);
    }

    [Fact]
    public void Junchan_And_Chanta_ReduceWhenOpen()
    {
        var junchan = ScoreCalculator.Evaluate(Ctx("123m 789m 123p 789p 11s", "1s"))!;
        Assert.Equal(3, HanOf(junchan, "Джунчан"));

        var openJunchan = ScoreCalculator.Evaluate(Ctx(
            "789m 123p 789p 11s", "1s", melds: new[] { M(MeldKind.Chi, "123m") }))!;
        Assert.Equal(2, HanOf(openJunchan, "Джунчан"));

        var chanta = ScoreCalculator.Evaluate(Ctx("123m 789m 123p 789p E E", "E"))!;
        Assert.Equal(2, HanOf(chanta, "Чанта"));
    }

    [Fact]
    public void LittleThreeDragons_And_Ryanpeikou()
    {
        var shousangen = ScoreCalculator.Evaluate(Ctx("Wh Wh Wh Rd Rd Rd Gr Gr 123m 456p", "Gr"))!;
        Assert.Equal(2, HanOf(shousangen, "Сьосянген"));

        var ryanpeikou = ScoreCalculator.Evaluate(Ctx("112233m 112233p 55s", "5s"))!;
        Assert.Equal(3, HanOf(ryanpeikou, "Рянпейко"));
    }

    [Fact]
    public void DoraAlone_IsNotAWin()
    {
        var context = Ctx("456p 789p 123s 55m", "5m", melds: new[] { M(MeldKind.Chi, "123m") })
            with { DoraKinds = new[] { K("5m") } };

        Assert.Null(ScoreCalculator.Evaluate(context));
    }

    // ----- додаткові хани, ліміти -----

    [Fact]
    public void Dora_RedFives_AndLimits()
    {
        var baseHand = Ctx(Straight, "1p") with { IsRiichi = true };

        var oneDora = ScoreCalculator.Evaluate(baseHand with { DoraKinds = new[] { K("4m") } })!;
        Assert.Equal(5, oneDora.Han);
        Assert.Equal(LimitKind.Mangan, oneDora.Limit);
        Assert.Equal(8000, oneDora.RonPayment(false));

        var twoDora = ScoreCalculator.Evaluate(baseHand with { DoraKinds = new[] { K("5s") } })!;
        Assert.Equal(6, twoDora.Han);
        Assert.Equal(LimitKind.Haneman, twoDora.Limit);
        Assert.Equal(12000, twoDora.RonPayment(false));

        var ura = ScoreCalculator.Evaluate(baseHand with { UraDoraKinds = new[] { K("4m") } })!;
        Assert.Equal(5, ura.Han);

        var red = ScoreCalculator.Evaluate(Ctx("234m 567m 345p 678s 44s", "4s", tsumo: true, red: new[] { "5m" }))!;
        Assert.Equal(1, red.RedFiveCount);
        Assert.Equal(3, red.Han);
    }

    [Fact]
    public void SituationalYaku_AddOneHanEach()
    {
        var baseHand = Ctx(Straight, "1p") with { IsRiichi = true };

        Assert.Equal(5, ScoreCalculator.Evaluate(baseHand with { IsIppatsu = true })!.Han);
        Assert.Equal(5, ScoreCalculator.Evaluate(baseHand with { IsHoutei = true })!.Han);

        var doubleRiichi = Ctx(Straight, "1p") with { IsDoubleRiichi = true };
        Assert.Equal(5, ScoreCalculator.Evaluate(doubleRiichi)!.Han); // дабл-риити 2 + пінфу + ітцу(2)
    }

    [Fact]
    public void HandWithoutAWinningShape_IsNull()
    {
        Assert.Null(ScoreCalculator.Evaluate(Ctx("123m 456m 789m 123p 12s 5s", "5s") with { IsRiichi = true }));
    }
}
