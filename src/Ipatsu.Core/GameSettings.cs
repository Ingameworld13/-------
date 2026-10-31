namespace Ipatsu.Core;

public enum GameMode
{
    /// <summary>Тонсен: 4 раунди (вітер раунду — схід).</summary>
    Tonsen,

    /// <summary>Ханчан: 8 раундів (схід, потім південь).</summary>
    Hanchan,
}

/// <summary>Налаштування партії.</summary>
public sealed record GameSettings
{
    public GameMode Mode { get; init; } = GameMode.Tonsen;

    public int StartingPoints { get; init; } = 25000;

    /// <summary>Червоні п'ятірки (акадора) — перемикач у налаштуваннях.</summary>
    public bool RedFives { get; init; }

    /// <summary>Куітан: «Тільки прості» дозволено з відкритою рукою — перемикач у налаштуваннях.</summary>
    public bool Kuitan { get; init; } = true;

    /// <summary>Seed для відтворюваних партій (null — випадково).</summary>
    public int? Seed { get; init; }

    /// <summary>Місце користувача за столом.</summary>
    public int HumanSeat { get; init; } = 0;

    /// <summary>Місце першого дилера.</summary>
    public int StartingDealerSeat { get; init; } = 0;

    public int TotalRounds => Mode == GameMode.Tonsen ? 4 : 8;
}
