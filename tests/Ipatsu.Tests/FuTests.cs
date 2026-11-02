using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Підрахунок фу: база, очікування, трійки, Кани, пара-яку, округлення.</summary>
public class FuTests
{
    private static TileKind K(string text) => TileKind.Parse(text);

    private static List<Tile> Tiles(string hand)
    {
        var copies = new int[TileKind.Count];
        return TileKind.ParseMany(hand).Select(k => new Tile(k, copies[k.Index]++)).ToList();
    }

    private static Meld M(MeldKind kind, string hand, bool open)
    {
        var copies = new int[TileKind.Count];
        var tiles = TileKind.ParseMany(hand).Select(k => new Tile(k, copies[k.Index]++)).ToList();
        return new Meld(kind, tiles, open, open ? 0 : null);
    }

    /// <summary>Фу руки (Рон за замовчуванням, гравець — південь). Закрита рука отримує Риити, щоб було яку.</summary>
    private static int Fu(string concealed, string winning, bool tsumo = false, TileKind? seat = null, params Meld[] melds)
    {
        var tiles = Tiles(concealed);
        var context = new WinContext
        {
            ConcealedTiles = tiles,
            Melds = melds,
            WinningTile = tiles.Last(t => t.Kind == K(winning)),
            IsTsumo = tsumo,
            SeatWind = seat ?? TileKind.South,
            RoundWind = TileKind.East,
            IsRiichi = melds.All(m => !m.IsOpen),
        };
        var score = ScoreCalculator.Evaluate(context);
        Assert.NotNull(score);
        return score!.Fu;
    }

    private const string Base = "123m 456m 789p 234s 99s";

    // ----- база та очікування -----

    [Fact]
    public void Pinfu_Tsumo_Is20_Ron_Is30()
    {
        Assert.Equal(20, Fu("234m 456m 345p 678s 99s", "4m", tsumo: true));
        Assert.Equal(30, Fu("234m 456m 345p 678s 99s", "4m"));
    }

    [Fact]
    public void Kanchan_Penchan_Tanki_EachAdd2_ClosedRon()
    {
        Assert.Equal(40, Fu(Base, "3s"));                              // канчан: 20+10+2 = 32
        Assert.Equal(40, Fu("123m 456m 789p 789s 99s", "7s"));         // пенчан: 32
        Assert.Equal(40, Fu(Base, "9s"));                              // танкі: 32
    }

    [Fact]
    public void ClosedTsumo_Adds2_ButNotWithPinfu()
    {
        Assert.Equal(30, Fu(Base, "3s", tsumo: true));                 // 20+2+2 = 24 → 30
    }

    // ----- трійки й Кани -----

    [Fact]
    public void ClosedTriplets_SimpleIs4_TerminalOrHonorIs8()
    {
        Assert.Equal(40, Fu("222m 456m 789p 234s 99s", "4s"));        // 20+10+4 = 34
        Assert.Equal(40, Fu("111m 456m 789p 234s 99s", "4s"));        // 20+10+8 = 38
        Assert.Equal(40, Fu("E E E 456m 789p 234s 99s", "4s"));       // 38
    }

    [Fact]
    public void OpenMelds_PonAndKan_FollowTheTable()
    {
        const string rest = "234m 567m 678s 44s";

        Assert.Equal(30, Fu(rest, "2m", melds: M(MeldKind.Chi, "345p", true)));       // 20 → мінімум 30
        Assert.Equal(30, Fu(rest, "2m", melds: M(MeldKind.Pon, "555p", true)));       // 22 → 30
        Assert.Equal(30, Fu(rest, "2m", melds: M(MeldKind.Pon, "Rd Rd Rd", true)));   // 24 → 30
        Assert.Equal(30, Fu(rest, "2m", melds: M(MeldKind.Kan, "5p 5p 5p 5p", true))); // відкритий простий Кан 8: 28 → 30
        Assert.Equal(40, Fu(rest, "2m", melds: M(MeldKind.Kan, "Rd Rd Rd Rd", true))); // відкритий Кан благородних 16: 36 → 40
    }

    [Fact]
    public void ClosedKan_Simple_Is16_SoClosedRonGives46Rounded50()
    {
        Assert.Equal(50, Fu("234m 567m 678s 44s", "2m", melds: M(MeldKind.Kan, "5p 5p 5p 5p", false)));
    }

    // ----- пара-яку -----

    [Fact]
    public void YakuhaiPair_DragonAdds2_DoubleWindAdds4()
    {
        Assert.Equal(40, Fu("111m 456m 789p 234s Rd Rd", "4s", tsumo: true));                 // 20+2+8+2 = 32 → 40
        Assert.Equal(50, Fu("111m 456m 789p 234s E E", "4s", seat: TileKind.East));           // 20+10+8+4 = 42 → 50
        Assert.Equal(40, Fu("111m 456m 789p 234s E E", "4s", seat: TileKind.South));          // 20+10+8+2 = 40
    }

    [Fact]
    public void SevenPairs_Is25Fu_Always()
    {
        Assert.Equal(25, Fu("11m 33m 55p 77p 99s 22s E E", "E"));
        Assert.Equal(25, Fu("11m 33m 55p 77p 99s 22s E E", "E", tsumo: true));
    }
}
