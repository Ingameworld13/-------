using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Таблиця виплат (Рон/Цумо, дилер/недилер, округлення) і пороги лімітів.</summary>
public class ScoringTableTests
{
    private static TileKind K(string text) => TileKind.Parse(text);

    private static WinScore WithBase(int basePoints) =>
        new(WinShape.Standard, Array.Empty<YakuEntry>(), 0, 0, 0, 0, 0, 0, LimitKind.None, basePoints);

    [Theory]
    //   база  Рон(не дилер)  Рон(дилер)  Цумо(не дилер): дилер/інші  Цумо(дилер): кожен
    [InlineData(240, 1000, 1500, 500, 300, 500)]      // 1 хан 30 фу
    [InlineData(480, 2000, 2900, 1000, 500, 1000)]    // 2 хани 30 фу
    [InlineData(640, 2600, 3900, 1300, 700, 1300)]    // 3 хани 20 фу
    [InlineData(960, 3900, 5800, 2000, 1000, 2000)]   // 3 хани 30 фу
    [InlineData(1920, 7700, 11600, 3900, 2000, 3900)] // 4 хани 30 фу
    [InlineData(2000, 8000, 12000, 4000, 2000, 4000)] // манган
    [InlineData(3000, 12000, 18000, 6000, 3000, 6000)] // хането
    [InlineData(4000, 16000, 24000, 8000, 4000, 8000)] // байман
    [InlineData(6000, 24000, 36000, 12000, 6000, 12000)] // санбайман
    [InlineData(8000, 32000, 48000, 16000, 8000, 16000)] // ятьюман
    public void Payments_FollowTheStandardTable_RoundedUpTo100(
        int basePoints, int ronOther, int ronDealer, int tsumoDealerPays, int tsumoOthersPay, int tsumoDealerEach)
    {
        var score = WithBase(basePoints);

        Assert.Equal(ronOther, score.RonPayment(winnerIsDealer: false));
        Assert.Equal(ronDealer, score.RonPayment(winnerIsDealer: true));
        Assert.Equal((tsumoDealerPays, tsumoOthersPay), score.TsumoPayments(winnerIsDealer: false));
        Assert.Equal((tsumoDealerEach, tsumoDealerEach), score.TsumoPayments(winnerIsDealer: true));
    }

    // Рука: Риити + Пінфу (2 хани, 30 фу при Рон); дві «4m» дають по 2 дори за кожну позначену дору.
    private static WinScore? Evaluate(params string[] doraKinds)
    {
        var tiles = TileKind.ParseMany("234m 456m 345p 678s 99s")
            .Select((k, i) => new Tile(k, i % 4))
            .ToList();
        var context = new WinContext
        {
            ConcealedTiles = tiles,
            WinningTile = tiles.Last(t => t.Kind == K("4m")),
            IsTsumo = false,
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
            IsRiichi = true,
            DoraKinds = doraKinds.Select(K).ToList(),
        };
        return ScoreCalculator.Evaluate(context);
    }

    [Fact]
    public void RiichiPinfu_WithoutDora_Is2Han30Fu_Base480()
    {
        var score = Evaluate()!;

        Assert.Equal(2, score.Han);
        Assert.Equal(30, score.Fu);
        Assert.Equal(480, score.BasePoints);
        Assert.Equal(LimitKind.None, score.Limit);
    }

    [Theory]
    [InlineData(3, 5, LimitKind.Mangan, 2000)]        // 4m×2 + 2m×1 = 3 дори
    [InlineData(4, 6, LimitKind.Haneman, 3000)]
    [InlineData(6, 8, LimitKind.Baiman, 4000)]
    [InlineData(9, 11, LimitKind.Sanbaiman, 6000)]
    [InlineData(11, 13, LimitKind.KazoeYakuman, 8000)]
    public void Limits_SwitchAtTheStandardHanThresholds(int dora, int han, LimitKind limit, int basePoints)
    {
        var score = Evaluate(DoraKindsFor(dora))!;

        Assert.Equal(dora, score.DoraCount);
        Assert.Equal(han, score.Han);
        Assert.Equal(limit, score.Limit);
        Assert.Equal(basePoints, score.BasePoints);
    }

    // 4m є двічі в руці (по 2 дори за кожну позначку), 2m — один раз.
    private static string[] DoraKindsFor(int dora) => dora switch
    {
        3 => new[] { "4m", "2m" },
        4 => new[] { "4m", "4m" },
        6 => new[] { "4m", "4m", "2m", "2m" },
        9 => new[] { "4m", "4m", "4m", "2m", "2m", "2m" },
        11 => new[] { "4m", "4m", "4m", "4m", "2m", "2m", "2m" },
        _ => throw new ArgumentOutOfRangeException(nameof(dora)),
    };

    [Fact]
    public void FourHan30Fu_IsNotRoundedUpToMangan()
    {
        // 4 хани 30 фу = 1920 бази (7700 при Рон недилера), а не 8000
        var score = Evaluate("4m")!;   // 2 + 2 дори = 4 хани

        Assert.Equal(4, score.Han);
        Assert.Equal(1920, score.BasePoints);
        Assert.Equal(LimitKind.None, score.Limit);
        Assert.Equal(7700, score.RonPayment(winnerIsDealer: false));
    }

    [Fact]
    public void DoubleYakuman_PaysDouble()
    {
        // Дайсянген + Цуїсо (+ Сууанко при Рон на танкі): кілька ятьюманів множаться
        var tiles = TileKind.ParseMany("Wh Wh Wh Gr Gr Gr Rd Rd Rd E E E S S")
            .Select((k, i) => new Tile(k, i % 4))
            .ToList();
        var context = new WinContext
        {
            ConcealedTiles = tiles,
            WinningTile = tiles.Last(t => t.Kind == K("S")),
            SeatWind = TileKind.South,
            RoundWind = TileKind.East,
        };

        var score = ScoreCalculator.Evaluate(context)!;

        Assert.True(score.YakumanCount >= 2);
        Assert.Equal(LimitKind.Yakuman, score.Limit);
        Assert.Equal(8000 * score.YakumanCount, score.BasePoints);
        Assert.Equal(32000 * score.YakumanCount, score.RonPayment(winnerIsDealer: false));
    }
}
