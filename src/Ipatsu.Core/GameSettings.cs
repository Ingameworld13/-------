namespace Ipatsu.Core;

public enum GameMode
{
    /// Тонсен: 4 раунди
    Tonsen,
    /// Ханчан: 8 раундів
    Hanchan,
}

/// Налаштування партії.
public sealed record GameSettings
{
    public GameMode Mode { get; init; } = GameMode.Tonsen;
    public int StartingPoints { get; init; } = 25000;
    /// Червоні п'ятірки (акадора)
    public bool RedFives { get; init; }
    /// Куітан: Тільки прості
    public bool Kuitan { get; init; } = true;
    /// Seed партій
    public int? Seed { get; init; }
    /// Місце користувача за столом
    public int HumanSeat { get; init; } = 0;
    /// Місце першого дилера
    public int StartingDealerSeat { get; init; } = 0;
    public int TotalRounds => Mode == GameMode.Tonsen ? 4 : 8;
}
