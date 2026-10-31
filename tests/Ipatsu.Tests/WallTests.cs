using Ipatsu.Core;

namespace Ipatsu.Tests;

public class WallTests
{
    [Fact]
    public void NewWall_Has122LiveTiles_AndOneDoraIndicator()
    {
        var wall = Wall.CreateShuffled(1);

        Assert.Equal(122, wall.RemainingLive);
        Assert.Single(wall.DoraIndicators);
        Assert.Single(wall.UraDoraIndicators);
        Assert.Single(wall.DoraKinds);
    }

    [Fact]
    public void SameSeed_GivesSameOrder_DifferentSeed_Differs()
    {
        var a = DrawAll(Wall.CreateShuffled(42));
        var b = DrawAll(Wall.CreateShuffled(42));
        var c = DrawAll(Wall.CreateShuffled(43));

        Assert.Equal(a, b);
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void DrawingAllLiveTiles_GivesUniqueTiles_ThenThrows()
    {
        var wall = Wall.CreateShuffled(7);

        var ids = DrawAll(wall);

        Assert.Equal(122, ids.Count);
        Assert.Equal(122, ids.Distinct().Count());
        Assert.True(wall.IsExhausted);
        Assert.Throws<InvalidOperationException>(() => wall.DrawLive());
    }

    [Fact]
    public void Shuffle_ActuallyChangesOrder()
    {
        var sorted = TileSet.CreateFullSet().Take(122).Select(t => t.Id).ToList();

        Assert.NotEqual(sorted, DrawAll(Wall.CreateShuffled(5)));
    }

    [Fact]
    public void AllWallTiles_AreUnique_AcrossLiveDeadAndIndicators()
    {
        var wall = Wall.CreateShuffled(11);
        var ids = new List<int>();
        for (var i = 0; i < 4; i++)
        {
            ids.Add(wall.DrawRinshan().Id);
            if (i < 3)
            {
                wall.RevealNextDora();
            }
        }

        wall.RevealNextDora();
        ids.AddRange(wall.DoraIndicators.Select(t => t.Id));
        ids.AddRange(wall.UraDoraIndicators.Select(t => t.Id));
        ids.AddRange(DrawAll(wall));

        Assert.Equal(4 + 5 + 5 + 118, ids.Count);
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Rinshan_ShrinksLiveWall_AndIsLimitedToFour()
    {
        var wall = Wall.CreateShuffled(3);

        for (var i = 1; i <= 4; i++)
        {
            wall.DrawRinshan();
            Assert.Equal(122 - i, wall.RemainingLive);
        }

        Assert.Throws<InvalidOperationException>(() => wall.DrawRinshan());
    }

    [Fact]
    public void RevealDora_AddsIndicators_UpToFive()
    {
        var wall = Wall.CreateShuffled(9);

        for (var i = 2; i <= 5; i++)
        {
            wall.RevealNextDora();
            Assert.Equal(i, wall.DoraIndicators.Count);
            Assert.Equal(i, wall.UraDoraIndicators.Count);
        }

        Assert.Throws<InvalidOperationException>(() => wall.RevealNextDora());
    }

    [Fact]
    public void DoraKinds_AreNextAfterIndicators()
    {
        var wall = Wall.CreateShuffled(13);
        wall.RevealNextDora();

        var expected = wall.DoraIndicators.Select(t => t.Kind.DoraFromIndicator());
        Assert.Equal(expected, wall.DoraKinds);
    }

    [Fact]
    public void Constructor_RejectsIncompleteSet()
    {
        var tiles = TileSet.CreateFullSet().Take(100);
        Assert.Throws<ArgumentException>(() => new Wall(tiles, new Random(1)));
    }

    private static List<int> DrawAll(Wall wall)
    {
        var ids = new List<int>();
        while (!wall.IsExhausted)
        {
            ids.Add(wall.DrawLive().Id);
        }

        return ids;
    }
}
