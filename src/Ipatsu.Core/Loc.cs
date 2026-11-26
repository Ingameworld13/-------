using System.Globalization;

namespace Ipatsu.Core;

public enum Language
{
    /// Українська
    Uk,
    ///  Англійська
    English,
}
public static partial class Loc
{
    private static readonly Lazy<Dictionary<string, string>> EnglishLazy = new(BuildEnglish);

    /// Мова Інтерфейсу
    public static Language Current { get; set; } = Language.Uk;

    /// Ключі з англійським перекладом
    public static IReadOnlyDictionary<string, string> EnglishTable => EnglishLazy.Value;

    public static string T(string uk) => Translate(uk, Current);

    public static string T(string uk, params object[] args) =>
        string.Format(CultureInfo.InvariantCulture, Translate(uk, Current), args);

    /// Переклад на явно задану мову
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
    /// Усі англійські таблиці
    private static IEnumerable<IReadOnlyDictionary<string, string>> EnglishTables()
    {
        yield return CoreEn;
        yield return GameEn;
        yield return RulesEn;
    }
}