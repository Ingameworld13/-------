using System.Text.RegularExpressions;
using Ipatsu.Core;

namespace Ipatsu.Tests;

public class LocTests
{
    private static readonly Regex Placeholder = new(@"\{(\d+)(?::[^}]*)?\}", RegexOptions.Compiled);

    private static string SolutionRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Ipatsu.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("Ipatsu.sln не знайдено.");
    }

    /// <summary>Усі літерали у викликах Loc.T("...") у вихідному коді (Core і Game).</summary>
    private static IEnumerable<(string File, string Key)> SourceKeys()
    {
        var literal = new Regex(@"Loc\.T\(\s*""((?:[^""\\]|\\.)*)""", RegexOptions.Compiled);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(SolutionRoot(), "src"), "*.cs", SearchOption.AllDirectories))
        {
            if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") ||
                file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            {
                continue;
            }

            foreach (System.Text.RegularExpressions.Match m in literal.Matches(File.ReadAllText(file)))
            {
                yield return (Path.GetFileName(file), Regex.Unescape(m.Groups[1].Value));
            }
        }
    }

    [Fact]
    public void EveryKeyUsedInSource_HasEnglishTranslation()
    {
        var missing = SourceKeys()
            .Where(k => !Loc.EnglishTable.ContainsKey(k.Key))
            .Select(k => $"{k.File}: {k.Key}")
            .Distinct()
            .ToList();
        Assert.True(missing.Count == 0, "Немає англійського перекладу:\n" + string.Join("\n", missing));
    }

    [Fact]
    public void EnglishTable_HasNoEmptyValues_AndPlaceholdersMatch()
    {
        foreach (var (key, value) in Loc.EnglishTable)
        {
            Assert.False(string.IsNullOrWhiteSpace(value), $"Порожній переклад: {key}");
            var uk = Placeholder.Matches(key).Select(m => m.Value).OrderBy(x => x).ToList();
            var en = Placeholder.Matches(value).Select(m => m.Value).OrderBy(x => x).ToList();
            Assert.True(uk.SequenceEqual(en), $"Різні параметри: «{key}» / «{value}»");
        }
    }

    [Fact]
    public void Translate_FallsBackToKey_ForUkrainianAndUnknownText()
    {
        Assert.Equal("Пінфу", Loc.Translate("Пінфу", Language.Uk));
        Assert.Equal("Pinfu", Loc.Translate("Пінфу", Language.English));
        Assert.Equal("Невідомий текст", Loc.Translate("Невідомий текст", Language.English));
    }

    [Fact]
    public void Current_DefaultsToUkrainian_SoExistingTextIsUnchanged()
    {
        Assert.Equal(Language.Uk, Loc.Current);
        Assert.Equal("5 бамбук", new TileKind(Suit.Sou, 5).DisplayName);
    }

    [Fact]
    public void Language_IsSavedAndLoaded_AndInvalidValueFallsBack()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ipatsu_lang_{Guid.NewGuid():N}.json");
        try
        {
            new UserSettings { Language = Language.English }.Save(path);
            Assert.Equal(Language.English, UserSettings.Load(path).Language);
            Assert.Equal(Language.English, (new UserSettings { Language = (Language)99 }).Normalize().Language);
        }
        finally
        {
            File.Delete(path);
        }
    }
}