using Ipatsu.Core;

namespace Ipatsu.Tests;

public class RulesContentTests
{
    public static IEnumerable<object[]> AllGuides() => RulesContent.Yaku.Select(g => new object[] { g.Key });

    [Theory]
    [MemberData(nameof(AllGuides))]
    public void Example_ReallyScoresTheDocumentedYaku(string key)
    {
        var guide = RulesContent.Yaku.Single(g => g.Key == key);
        var score = ScoreCalculator.Evaluate(guide.Example.ToContext());

        Assert.NotNull(score);
        var entry = score!.Yaku.FirstOrDefault(y => y.Name.StartsWith(guide.Key, StringComparison.Ordinal));
        Assert.True(entry is not null,
            $"{guide.Key}: у прикладі немає цього яку. Є: {string.Join(", ", score.Yaku.Select(y => y.Name))}");

        if (guide.IsYakuman)
        {
            Assert.True(entry!.IsYakuman, $"{guide.Key}: очікувався ятьюман");
            Assert.Equal(guide.YakumanCount, entry.YakumanCount);
            Assert.Equal(13 * guide.YakumanCount, guide.Han);
        }
        else
        {
            Assert.Equal(guide.Han, entry!.Han);
        }
    }

    [Fact]
    public void Examples_HaveFourteenTilesIncludingKanTilesAsThree()
    {
        foreach (var guide in RulesContent.Yaku)
        {
            var (concealed, melds) = guide.Example.Build();
            var size = concealed.Count + melds.Sum(m => 3);
            Assert.True(size == 14, $"{guide.Key}: у прикладі {size} кісток замість 14");
            Assert.Contains(concealed, t => t.Kind == TileKind.Parse(guide.Example.Winning));
        }
    }

    [Fact]
    public void Yaku_KeysAreUnique_AndCategoriesKnown()
    {
        Assert.Equal(RulesContent.Yaku.Count, RulesContent.Yaku.Select(g => g.Key).Distinct().Count());
        Assert.All(RulesContent.Yaku, g => Assert.Contains(g.Category, RulesContent.Categories));
        Assert.All(RulesContent.Yaku, g => Assert.False(string.IsNullOrWhiteSpace(g.Description)));
    }

    [Fact]
    public void Sections_HaveUniqueTitlesAndText()
    {
        Assert.Equal(RulesContent.Sections.Count, RulesContent.Sections.Select(s => s.Title).Distinct().Count());
        Assert.All(RulesContent.Sections, s => Assert.False(string.IsNullOrWhiteSpace(s.Body)));
    }

    [Fact]
    public void CostText_DescribesClosedAndOpenValues()
    {
        var chinitsu = RulesContent.Yaku.Single(g => g.Key == "Чиніцу");
        Assert.Equal("6 ханів (закрита рука), 5 ханів (відкрита рука)", chinitsu.CostText);

        var riichi = RulesContent.Yaku.Single(g => g.Key == "Риити");
        Assert.Equal("1 хан (закрита рука); з відкритою рукою не діє", riichi.CostText);

        Assert.Equal("Подвійний ятьюман (×2)", RulesContent.Yaku.Single(g => g.Key == "Дайсусі").CostText);
    }
}
