using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ipatsu.Core;

/// <summary>
/// Д3. Налаштування користувача (меню «Налаштування»): куітан, акадора, режим, швидкість ботів, гучність.
/// Зберігаються в JSON; пошкоджений або відсутній файл дає значення за замовчуванням.
/// </summary>
public sealed record UserSettings
{
    public const int MaxBotDelayMs = 2000;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public GameMode Mode { get; init; } = GameMode.Tonsen;

    public bool Kuitan { get; init; } = true;

    public bool RedFives { get; init; }

    /// <summary>Складність ботів: легкий, середній, важкий.</summary>
    public BotLevel BotLevel { get; init; } = BotLevel.Normal;

    /// <summary>Пауза між діями ботів, мс (0 — миттєво).</summary>
    public int BotDelayMs { get; init; } = 600;

    /// <summary>Гучність 0..100 (звуки з'являться в Д5).</summary>
    public int Volume { get; init; } = 70;

    /// <summary>Анімації столу (роздача, скид, добір, злиття, написи).</summary>
    public bool Animations { get; init; } = true;

    /// <summary>Мова інтерфейсу (англійська за замовчуванням).</summary>
    public Language Language { get; init; } = Language.English;

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Ipatsu", "settings.json");

    /// <summary>Налаштування партії для Core.</summary>
    public GameSettings ToGameSettings(int? seed = null) =>
        new() { Mode = Mode, Kuitan = Kuitan, RedFives = RedFives, Seed = seed };

    /// <summary>Повертає копію зі значеннями в допустимих межах.</summary>
    public UserSettings Normalize() => this with
    {
        BotDelayMs = Math.Clamp(BotDelayMs, 0, MaxBotDelayMs),
        Volume = Math.Clamp(Volume, 0, 100),
        Mode = Enum.IsDefined(Mode) ? Mode : GameMode.Tonsen,
        BotLevel = Enum.IsDefined(BotLevel) ? BotLevel : BotLevel.Normal,
        Language = Enum.IsDefined(Language) ? Language : Language.English,
    };

    public static UserSettings Load(string? path = null)
    {
        try
        {
            path ??= DefaultPath;
            if (File.Exists(path) &&
                JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(path), JsonOptions) is { } loaded)
            {
                return loaded.Normalize();
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // Пошкоджений файл ігноруємо: беремо значення за замовчуванням.
        }

        return new UserSettings();
    }

    public void Save(string? path = null)
    {
        path ??= DefaultPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(Normalize(), JsonOptions));
    }
}
