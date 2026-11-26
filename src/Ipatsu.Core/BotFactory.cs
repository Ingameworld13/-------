namespace Ipatsu.Core;

/// Рівень складності ботів
public enum BotLevel
{
    Easy,
    Normal,
    Hard,
}

/// Параметри ботів
public sealed record ShantenBotOptions
{
    /// Імовірність скинути випадкову кістку
    public double MistakeRate { get; init; }

    /// Захист від Риити
    public bool Defensive { get; init; }

    /// Кража кісток та кан
    public bool UseCalls { get; init; } = true;

    /// Оголошує Риити
    public bool UseRiichi { get; init; } = true;
}

public static class BotFactory
{
    /// Створення ботів різної складності
    public static IBot Create(BotLevel level, Random? random = null) => level switch
    {
        BotLevel.Easy => new ShantenBot(random, new ShantenBotOptions { MistakeRate = 0.35, UseCalls = false, UseRiichi = false }),
        BotLevel.Hard => new ShantenBot(random, new ShantenBotOptions { Defensive = true }),
        _ => new ShantenBot(random),
    };

    public static string DisplayName(BotLevel level) => level switch
    {
        BotLevel.Easy => Loc.T("Легкий"),
        BotLevel.Hard => Loc.T("Важкий"),
        _ => Loc.T("Середній"),
    };
}
