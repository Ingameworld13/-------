namespace Ipatsu.Core;

public enum LimitKind
{
    None,
    Mangan,
    Haneman,
    Baiman,
    Sanbaiman,

    /// <summary>13+ ханів без яку-ятьюман (казое-ятьюман).</summary>
    KazoeYakuman,
    Yakuman,
}

/// <summary>Одна комбінація (яку) у виграшній руці. <see cref="YakumanCount"/> &gt; 0 — це ятьюман.</summary>
public sealed record YakuEntry(string Name, int Han, int YakumanCount = 0)
{
    public bool IsYakuman => YakumanCount > 0;
}

/// <summary>Вихідні дані для підрахунку виграшної руки.</summary>
public sealed record WinContext
{
    /// <summary>Приховані кістки руки разом з виграшною кісткою (для Рон виграшна кістка додається до руки).</summary>
    public required IReadOnlyList<Tile> ConcealedTiles { get; init; }

    public IReadOnlyList<Meld> Melds { get; init; } = Array.Empty<Meld>();

    public required Tile WinningTile { get; init; }

    public bool IsTsumo { get; init; }

    public required TileKind SeatWind { get; init; }

    public required TileKind RoundWind { get; init; }

    public bool IsDealer { get; init; }

    public bool IsRiichi { get; init; }

    public bool IsDoubleRiichi { get; init; }

    public bool IsIppatsu { get; init; }

    /// <summary>Цумо на останній кістці живої стіни.</summary>
    public bool IsHaitei { get; init; }

    /// <summary>Рон на останній скинутій кістці.</summary>
    public bool IsHoutei { get; init; }

    /// <summary>Цумо на кістці після Кану.</summary>
    public bool IsRinshan { get; init; }

    /// <summary>Перемога дилера на початковій руці.</summary>
    public bool IsTenhou { get; init; }

    /// <summary>Перемога недилера на першому доборі, до будь-яких злиттів.</summary>
    public bool IsChiihou { get; init; }

    public IReadOnlyList<TileKind> DoraKinds { get; init; } = Array.Empty<TileKind>();

    public IReadOnlyList<TileKind> UraDoraKinds { get; init; } = Array.Empty<TileKind>();

    /// <summary>Куітан: «Тільки прості» діє й з відкритою рукою.</summary>
    public bool Kuitan { get; init; } = true;
}

/// <summary>Результат підрахунку виграшної руки.</summary>
public sealed record WinScore(
    WinShape Shape,
    IReadOnlyList<YakuEntry> Yaku,
    int DoraCount,
    int UraDoraCount,
    int RedFiveCount,
    int Han,
    int Fu,
    int YakumanCount,
    LimitKind Limit,
    int BasePoints)
{
    /// <summary>Скільки платить той, хто скинув виграшну кістку (Рон).</summary>
    public int RonPayment(bool winnerIsDealer) => RoundUp(BasePoints * (winnerIsDealer ? 6 : 4));

    /// <summary>Цумо: скільки платить дилер і скільки кожен з інших гравців.</summary>
    public (int FromDealer, int FromOthers) TsumoPayments(bool winnerIsDealer) =>
        winnerIsDealer
            ? (RoundUp(BasePoints * 2), RoundUp(BasePoints * 2))
            : (RoundUp(BasePoints * 2), RoundUp(BasePoints));

    private static int RoundUp(int points) => (points + 99) / 100 * 100;
}
