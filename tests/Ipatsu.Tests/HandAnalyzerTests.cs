using Ipatsu.Core;

namespace Ipatsu.Tests;

public class HandAnalyzerTests
{
    private static TileCounts C(string hand) => TileCounts.Parse(hand);

    private static List<TileKind> Kinds(string hand) =>
        TileKind.ParseMany(hand).OrderBy(k => k.Index).ToList();

    // ----- розбиття -----

    [Fact]
    public void Decompose_SimpleHand_GivesOneDecomposition()
    {
        var result = HandAnalyzer.Decompose(C("123m 456m 789m 123p 11s"));

        var only = Assert.Single(result);
        Assert.Equal(TileKind.Parse("1s"), only.Pair);
        Assert.Equal(4, only.Sets.Count);
        Assert.All(only.Sets, s => Assert.Equal(SetType.Sequence, s.Type));
    }

    [Fact]
    public void Decompose_AmbiguousHand_GivesSeveralDecompositions()
    {
        // 111222333444m + 55p можна розбити і трійками, і послідовностями
        var result = HandAnalyzer.Decompose(C("111222333444m 55p"));

        Assert.True(result.Count >= 2);
        Assert.All(result, d => Assert.Equal(4, d.Sets.Count));
        Assert.All(result, d => Assert.Equal(TileKind.Parse("5p"), d.Pair));
    }

    [Fact]
    public void Decompose_WithMeld_NeedsFewerTiles()
    {
        // одне злиття: у прихованій руці 3 набори + пара = 11 кісток
        var result = HandAnalyzer.Decompose(C("123m 456m 789m 11s"), meldCount: 1);

        Assert.Single(result);
        Assert.Equal(3, result[0].Sets.Count);
        Assert.Empty(HandAnalyzer.Decompose(C("123m 456m 789m 11s"), meldCount: 0));
    }

    [Fact]
    public void Decompose_NoWrapAroundSequences()
    {
        Assert.Empty(HandAnalyzer.Decompose(C("123m 456m 789m 891p 11s")));
    }

    [Fact]
    public void Decompose_HonorTriplets_AreNotSequences()
    {
        var result = HandAnalyzer.Decompose(C("123m 456m E E E S S S 11p"));

        var only = Assert.Single(result);
        Assert.Equal(2, only.Sets.Count(s => s.Type == SetType.Triplet));
    }

    // ----- перемога -----

    [Fact]
    public void WinShapes_Standard()
    {
        Assert.Equal(new[] { WinShape.Standard }, HandAnalyzer.GetWinShapes(C("123m 456m 789m 123p 11s")));
    }

    [Fact]
    public void WinShapes_SevenPairs()
    {
        var hand = C("11m 33m 55p 77p 99s 22s E E");

        Assert.Equal(new[] { WinShape.SevenPairs }, HandAnalyzer.GetWinShapes(hand));
    }

    [Fact]
    public void SevenPairs_FourOfAKind_IsNotTwoPairs()
    {
        Assert.False(HandAnalyzer.IsSevenPairs(C("1111m 22m 33m 44m 55m 66m")));
    }

    [Fact]
    public void WinShapes_SevenPairs_CanAlsoBeStandard()
    {
        var shapes = HandAnalyzer.GetWinShapes(C("11m 22m 33m 44m 55m 66m 77m"));

        Assert.Contains(WinShape.SevenPairs, shapes);
        Assert.Contains(WinShape.Standard, shapes);
    }

    [Fact]
    public void WinShapes_ThirteenOrphans()
    {
        var hand = C("19m 19p 19s E S W N Wh Rd Gr 1m");

        Assert.Equal(new[] { WinShape.ThirteenOrphans }, HandAnalyzer.GetWinShapes(hand));
    }

    [Fact]
    public void ThirteenOrphans_RequiresAllOrphans()
    {
        Assert.False(HandAnalyzer.IsComplete(C("19m 19p 19s E S W N Wh Rd 2m 2m")));
    }

    [Fact]
    public void IncompleteOrWrongSizeHand_IsNotComplete()
    {
        Assert.False(HandAnalyzer.IsComplete(C("123m 456m 789m 123p 12s")));
        Assert.False(HandAnalyzer.IsComplete(C("123m 456m 789m 123p 1s")));
    }

    [Fact]
    public void MeldedHand_CanWin_ButNotWithSevenPairsOrOrphans()
    {
        Assert.True(HandAnalyzer.IsComplete(C("123m 456m 789m 11s"), meldCount: 1));
        Assert.False(HandAnalyzer.IsSevenPairs(C("11m 33m 55p 77p 99s 22s E E"), meldCount: 1));
    }

    // ----- тенпай -----

    [Fact]
    public void Waits_Tanki()
    {
        Assert.Equal(Kinds("1s"), HandAnalyzer.GetWaits(C("123m 456m 789m 123p 1s")));
    }

    [Fact]
    public void Waits_Penchan_AndKanchan()
    {
        Assert.Equal(Kinds("3p"), HandAnalyzer.GetWaits(C("123m 456m 789m 12p 11s")));
        Assert.Equal(Kinds("2p"), HandAnalyzer.GetWaits(C("123m 456m 789m 13p 11s")));
    }

    [Fact]
    public void Waits_FourTileShape_WaitsOnBothEnds()
    {
        Assert.Equal(Kinds("1p 4p"), HandAnalyzer.GetWaits(C("123m 456m 789m 1234p")));
    }

    [Fact]
    public void Waits_NineGates_WaitOnAllNine()
    {
        Assert.Equal(Kinds("123456789m"), HandAnalyzer.GetWaits(C("1112345678999m")));
    }

    [Fact]
    public void Waits_SevenPairs_AndOrphans()
    {
        Assert.Equal(Kinds("E"), HandAnalyzer.GetWaits(C("11m 33m 55p 77p 99s 22s E")));
        Assert.Equal(Kinds("19m 19p 19s E S W N Wh Rd Gr"), HandAnalyzer.GetWaits(C("19m 19p 19s E S W N Wh Rd Gr")));
        Assert.Equal(Kinds("Gr"), HandAnalyzer.GetWaits(C("19m 19p 19s E S W N Wh Rd 1m")));
    }

    [Fact]
    public void Waits_AllFourCopiesVisible_IsNotAWait()
    {
        var hand = C("123m 456m 789m 123p 1s");

        Assert.Single(HandAnalyzer.GetWaits(hand));
        Assert.Empty(HandAnalyzer.GetWaits(hand, melded: C("111s")));
    }

    [Fact]
    public void Waits_NotTenpai_IsEmpty()
    {
        Assert.Empty(HandAnalyzer.GetWaits(C("123m 456m 789m 12p 3s 9s")));
        Assert.False(HandAnalyzer.IsTenpai(C("123m 456m 789m 12p 3s 9s")));
        Assert.True(HandAnalyzer.IsTenpai(C("123m 456m 789m 12p 11s")));
    }

    [Fact]
    public void Waits_WithMeld()
    {
        Assert.Equal(Kinds("3p"), HandAnalyzer.GetWaits(C("123m 456m 12p 11s"), meldCount: 1));
    }

    [Fact]
    public void TenpaiDiscards_FindsDiscardsThatGiveTenpai()
    {
        var result = HandAnalyzer.TenpaiDiscards(C("123m 456m 789m 12p 11s 9s"));

        var only = Assert.Single(result);
        Assert.Equal(TileKind.Parse("9s"), only.Key);
        Assert.Equal(Kinds("3p"), only.Value);
    }

    // ----- шантен -----

    [Fact]
    public void Shanten_CompleteHands_AreMinusOne()
    {
        Assert.Equal(-1, HandAnalyzer.Shanten(C("123m 456m 789m 123p 11s")));
        Assert.Equal(-1, HandAnalyzer.Shanten(C("11m 33m 55p 77p 99s 22s E E")));
        Assert.Equal(-1, HandAnalyzer.Shanten(C("19m 19p 19s E S W N Wh Rd Gr 1m")));
    }

    [Fact]
    public void Shanten_Tenpai_IsZero()
    {
        Assert.Equal(0, HandAnalyzer.Shanten(C("123m 456m 789m 123p 1s")));
        Assert.Equal(0, HandAnalyzer.Shanten(C("11m 33m 55p 77p 99s 22s E")));
        Assert.Equal(0, HandAnalyzer.Shanten(C("19m 19p 19s E S W N Wh Rd Gr")));
    }

    [Fact]
    public void Shanten_OneShanten()
    {
        Assert.Equal(1, HandAnalyzer.Shanten(C("123m 456m 789m 12p 3s 9s")));
    }

    [Fact]
    public void Shanten_ScatteredHand_UsesBestOfAllShapes()
    {
        // стандартна рука дала б 8, а тринадцять сиріт — 6
        Assert.Equal(6, HandAnalyzer.Shanten(C("1m 4m 7m 1p 4p 7p 1s 4s 7s E S W N")));
        Assert.Equal(8, HandAnalyzer.ShantenStandard(C("1m 4m 7m 1p 4p 7p 1s 4s 7s E S W N")));
    }

    [Fact]
    public void Shanten_FourteenTiles_ZeroMeansOneDiscardToTenpai()
    {
        Assert.Equal(0, HandAnalyzer.Shanten(C("123m 456m 789m 12p 11s 9s")));
    }

    [Fact]
    public void Shanten_WithMelds()
    {
        Assert.Equal(-1, HandAnalyzer.Shanten(C("123m 456m 789m 11s"), meldCount: 1));
        Assert.Equal(0, HandAnalyzer.Shanten(C("123m 456m 12p 11s"), meldCount: 1));
    }

    [Fact]
    public void Shanten_AgreesWithWaits_ForRandomHands()
    {
        var random = new Random(2024);
        for (var run = 0; run < 150; run++)
        {
            var wall = Wall.CreateShuffled(random.Next());
            var counts = new TileCounts(Enumerable.Range(0, 13).Select(_ => wall.DrawLive().Kind));

            var tenpai = HandAnalyzer.IsTenpai(counts);
            var shanten = HandAnalyzer.Shanten(counts);

            Assert.Equal(tenpai, shanten == 0);
        }
    }
}
