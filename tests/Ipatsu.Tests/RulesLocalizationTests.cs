using Ipatsu.Core;

namespace Ipatsu.Tests;

/// <summary>Тести, що змінюють глобальну мову, не повинні йти паралельно з іншими.</summary>
[CollectionDefinition("LocalizationState", DisableParallelization = true)]
public sealed class LocalizationStateCollection;

public class RulesLocalizationTests
{
    [Fact]
    public void EnglishSections_MatchUkrainianStructure()
    {
        var uk = RulesContent.SectionsIn(Language.Uk);
        var en = RulesContent.SectionsIn(Language.English);

        Assert.Equal(uk.Count, en.Count);
        Assert.Equal(en.Count, en.Select(s => s.Title).Distinct().Count());
        Assert.All(en, s =>
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Title));
            Assert.False(string.IsNullOrWhiteSpace(s.Body));
        });

        // Кількість пунктів-списків («•») і абзаців має збігатися: відсутній рядок одразу видно.
        for (var i = 0; i < uk.Count; i++)
        {
            Assert.True(
                uk[i].Body.Count(c => c == '•') == en[i].Body.Count(c => c == '•'),
                $"Розділ {i + 1} («{en[i].Title}»): різна кількість пунктів.");
            Assert.True(
                uk[i].Body.Split("\n\n").Length == en[i].Body.Split("\n\n").Length,
                $"Розділ {i + 1} («{en[i].Title}»): різна кількість абзаців.");
        }
    }

    [Fact]
    public void EnglishYaku_KeepKeysValuesAndExamples_AndTranslateTexts()
    {
        var uk = RulesContent.YakuIn(Language.Uk);
        var en = RulesContent.YakuIn(Language.English);

        Assert.Equal(uk.Count, en.Count);
        var categories = RulesContent.CategoriesIn(Language.English);
        Assert.Equal(RulesContent.CategoriesIn(Language.Uk).Count, categories.Count);

        for (var i = 0; i < uk.Count; i++)
        {
            Assert.Equal(uk[i].Key, en[i].Key);
            Assert.Equal(uk[i].Han, en[i].Han);
            Assert.Equal(uk[i].OpenHan, en[i].OpenHan);
            Assert.Equal(uk[i].YakumanCount, en[i].YakumanCount);
            Assert.Equal(uk[i].Example, en[i].Example);
            Assert.False(string.IsNullOrWhiteSpace(en[i].Title), uk[i].Key);
            Assert.False(string.IsNullOrWhiteSpace(en[i].Description), uk[i].Key);
            Assert.Contains(en[i].Category, categories);
            Assert.DoesNotContain(en[i].Description, uk.Select(g => g.Description));
        }
    }

    [Fact]
    public void EnglishText_ContainsNoUkrainianLetters()
    {
        var cyrillic = new System.Text.RegularExpressions.Regex("[А-Яа-яІіЇїЄєҐґ]");
        var texts = RulesContent.SectionsIn(Language.English).SelectMany(s => new[] { s.Title, s.Body })
            .Concat(RulesContent.YakuIn(Language.English).SelectMany(g => new[] { g.Title, g.Description, g.Category }))
            .Concat(Loc.EnglishTable.Values);

        var bad = texts.Where(t => cyrillic.IsMatch(t)).ToList();
        Assert.True(bad.Count == 0, "Кирилиця в англійських текстах:\n" + string.Join("\n", bad));
    }

    [Collection("LocalizationState")]
    public class CostTextTests
    {
        [Fact]
        public void CostText_IsEnglish_WhenEnglishSelected_AndUkrainianOtherwise()
        {
            var previous = Loc.Current;
            try
            {
                Loc.Current = Language.English;
                Assert.Equal("6 han (closed hand), 5 han (open hand)",
                    RulesContent.Yaku.Single(g => g.Key == "Чиніцу").CostText);
                Assert.Equal("Double yakuman (×2)", RulesContent.Yaku.Single(g => g.Key == "Дайсусі").CostText);
                Assert.Equal("1 han (closed hand); not valid with an open hand",
                    RulesContent.Yaku.Single(g => g.Key == "Пінфу").CostText);

                Loc.Current = Language.Uk;
                Assert.Equal("Подвійний ятьюман (×2)", RulesContent.Yaku.Single(g => g.Key == "Дайсусі").CostText);
            }
            finally
            {
                Loc.Current = previous;
            }
        }
    }
}