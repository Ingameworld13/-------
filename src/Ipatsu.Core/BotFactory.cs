namespace Ipatsu.Core;

/// <summary>Рівень складності ботів (налаштування користувача).</summary>
public enum BotLevel
{
    /// <summary>Легкий: часто скидає випадкові кістки, нічого не краде, не оголошує Риити.</summary>
    Easy,

    /// <summary>Середній: скид за шантеном/укесіре, Пон на яку-хай, Тянян, закритий Кан, Риити.</summary>
    Normal,

    /// <summary>Важкий: як середній, але захищається від суперників у Риити (безпечні кістки, не краде).</summary>
    Hard,
}

/// <summary>Параметри <see cref="ShantenBot"/>, що задають рівень складності.</summary>
public sealed record ShantenBotOptions
{
    /// <summary>Імовірність скинути випадкову кістку замість найкращої (0..1).</summary>
    public double MistakeRate { get; init; }

    /// <summary>Захист від суперників у Риити.</summary>
    public bool Defensive { get; init; }

    /// <summary>Чи краде кістки (Ти/Пон) і оголошує закритий Кан.</summary>
    public bool UseCalls { get; init; } = true;

    /// <summary>Чи оголошує Риити.</summary>
    public bool UseRiichi { get; init; } = true;
}

public static class BotFactory
{
    /// <summary>Створює бота обраного рівня; <paramref name="random"/> — для відтворюваних партій.</summary>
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
