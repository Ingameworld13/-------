using System.Globalization;

namespace Ipatsu.Core;

public enum Language
{
    /// <summary>Українська (мова за замовчуванням; тексти в коді записані саме нею).</summary>
    Uk,

    English,
}

/// <summary>
/// Локалізація «як у gettext»: ключ — українське речення з коду. Виклик T(речення) повертає переклад
/// поточною мовою; якщо перекладу немає (або мова українська) — повертає сам ключ.
/// Параметри пишуться як {0}, {1}. Таблиці англійського перекладу лежать у файлах <c>Loc.En.*.cs</c>.
/// </summary>
public static partial class Loc
{
    private static readonly Lazy<Dictionary<string, string>> EnglishLazy = new(BuildEnglish);

    /// <summary>Поточна мова інтерфейсу. Змінюється лише з потоку UI (при запуску та в налаштуваннях).</summary>
    public static Language Current { get; set; } = Language.Uk;

    /// <summary>Усі ключі з англійським перекладом (для тестів на повноту).</summary>
    public static IReadOnlyDictionary<string, string> EnglishTable => EnglishLazy.Value;

    public static string T(string uk) => Translate(uk, Current);

    public static string T(string uk, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, Translate(uk, Current), args);

    /// <summary>Переклад на явно задану мову (без глобального стану; зручно для тестів).</summary>
    public static string Translate(string uk, Language language) =>
        language == Language.English && EnglishLazy.Value.TryGetValue(uk, out var en) ? en : uk;

    private static Dictionary<string, string> BuildEnglish()
    {
        var all = new Dictionary<string, string>();
        foreach (var table in EnglishTables())
        {
            foreach (var (key, value) in table)
            {
                all[key] = value;
            }
        }

        return all;
    }

    /// <summary>Усі англійські таблиці (кожна область — у своєму файлі).</summary>
    private static IEnumerable<IReadOnlyDictionary<string, string>> EnglishTables()
    {
        yield return CoreEn;
        yield return GameEn;
        yield return RulesEn;
    }
}