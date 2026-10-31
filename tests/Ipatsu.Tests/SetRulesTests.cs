using Ipatsu.Core;

namespace Ipatsu.Tests;

public class SetRulesTests
{
    private static List<TileKind> K(string hand) => TileKind.ParseMany(hand);

    [Theory]
    [InlineData("123m", true)]
    [InlineData("321m", true)]
    [InlineData("231p", true)]
    [InlineData("789s", true)]
    [InlineData("891m", false)]
    [InlineData("124m", false)]
    [InlineData("122m", false)]
    public void Sequence_NumberedSuitConsecutive_NoWrapAround(string kinds, bool expected)
    {
        Assert.Equal(expected, SetRules.IsSequence(K(kinds)));
    }

    [Fact]
    public void Sequence_DifferentSuitsOrHonors_AreNotSequences()
    {
        Assert.False(SetRules.IsSequence(K("12m 3p")));
        Assert.False(SetRules.IsSequence(K("E S W")));
        Assert.False(SetRules.IsSequence(K("Wh Rd Gr")));
        Assert.False(SetRules.IsSequence(K("12m")));
    }

    [Fact]
    public void Triplet_Quad_Pair()
    {
        Assert.True(SetRules.IsTriplet(K("555p")));
        Assert.True(SetRules.IsTriplet(K("E E E")));
        Assert.False(SetRules.IsTriplet(K("55p 6p")));
        Assert.False(SetRules.IsTriplet(K("55p")));

        Assert.True(SetRules.IsQuad(K("5555p")));
        Assert.False(SetRules.IsQuad(K("555p")));

        Assert.True(SetRules.IsPair(K("Wh Wh")));
        Assert.True(SetRules.IsPair(K("99s")));
        Assert.False(SetRules.IsPair(K("9s 8s")));
    }

    [Fact]
    public void FormsSequence_ChecksDiscardedTileWithTwoHandTiles()
    {
        Assert.True(SetRules.FormsSequence(TileKind.Parse("3m"), TileKind.Parse("1m"), TileKind.Parse("2m")));
        Assert.True(SetRules.FormsSequence(TileKind.Parse("3m"), TileKind.Parse("4m"), TileKind.Parse("5m")));
        Assert.False(SetRules.FormsSequence(TileKind.Parse("3m"), TileKind.Parse("4m"), TileKind.Parse("6m")));
    }
}
