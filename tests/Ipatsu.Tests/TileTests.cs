using Ipatsu.Core;

namespace Ipatsu.Tests;

public class TileTests
{
    [Fact]
    public void FullSet_Has136Tiles_34Kinds_4CopiesEach_UniqueIds()
    {
        var set = TileSet.CreateFullSet();

        Assert.Equal(136, set.Count);
        Assert.Equal(136, set.Select(t => t.Id).Distinct().Count());
        Assert.Equal(34, set.Select(t => t.Kind).Distinct().Count());
        Assert.All(set.GroupBy(t => t.Kind), g => Assert.Equal(4, g.Count()));
    }

    [Fact]
    public void KindCategories_AreCorrect()
    {
        var kinds = TileKind.All().ToList();

        Assert.Equal(34, kinds.Count);
        Assert.Equal(7, kinds.Count(k => k.IsHonor));
        Assert.Equal(6, kinds.Count(k => k.IsTerminal));
        Assert.Equal(21, kinds.Count(k => k.IsSimple));
        Assert.Equal(13, kinds.Count(k => k.IsTerminalOrHonor));
        Assert.DoesNotContain(kinds, k => k.IsHonor && (k.IsTerminal || k.IsSimple));
    }

    [Fact]
    public void Index_RoundTrips_ForAllKinds()
    {
        for (var i = 0; i < TileKind.Count; i++)
        {
            Assert.Equal(i, TileKind.FromIndex(i).Index);
        }
    }

    [Fact]
    public void ToString_Parse_RoundTrips()
    {
        foreach (var kind in TileKind.All())
        {
            Assert.Equal(kind, TileKind.Parse(kind.ToString()));
        }
    }

    [Theory]
    [InlineData("4p", "5p")]
    [InlineData("9p", "1p")]
    [InlineData("9m", "1m")]
    [InlineData("E", "S")]
    [InlineData("N", "E")]
    [InlineData("Wh", "Rd")]
    [InlineData("Rd", "Gr")]
    [InlineData("Gr", "Wh")]
    public void Dora_FollowsIndicatorOrder(string indicator, string dora)
    {
        Assert.Equal(TileKind.Parse(dora), TileKind.Parse(indicator).DoraFromIndicator());
    }

    [Fact]
    public void ParseMany_ExpandsGroups()
    {
        var hand = TileKind.ParseMany("123m 45p E E Wh");

        Assert.Equal(8, hand.Count);
        Assert.Equal(TileKind.Parse("3m"), hand[2]);
        Assert.Equal(TileKind.East, hand[5]);
        Assert.Equal(TileKind.White, hand[7]);
    }

    [Fact]
    public void InvalidKind_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileKind(Suit.Dragon, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileKind(Suit.Pin, 0));
        Assert.Throws<FormatException>(() => TileKind.Parse("10p"));
    }

    [Fact]
    public void RedFives_AreExactlyThree_AndOnlyOnFives()
    {
        var red = TileSet.CreateFullSet(redFives: true).Where(t => t.IsRed).ToList();

        Assert.Equal(3, red.Count);
        Assert.All(red, t => Assert.Equal(5, t.Kind.Value));
        Assert.Empty(TileSet.CreateFullSet().Where(t => t.IsRed));
    }
}
