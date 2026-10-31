namespace Ipatsu.Core;

public enum SetType
{
    /// <summary>Послідовність (ти): три підряд кістки однієї масті.</summary>
    Sequence,

    /// <summary>Трійка (пон): три однакові кістки.</summary>
    Triplet,
}

/// <summary>Набір у розбитті руки. Для послідовності <see cref="First"/> — найменша кістка, для трійки — її вид.</summary>
public readonly record struct HandSet(SetType Type, TileKind First)
{
    public override string ToString() => Type == SetType.Triplet
        ? $"{First}{First}{First}"
        : $"{First}-{new TileKind(First.Suit, First.Value + 1)}-{new TileKind(First.Suit, First.Value + 2)}";
}

/// <summary>Одне з розбиттів руки на пару та набори.</summary>
public sealed record HandDecomposition(TileKind Pair, IReadOnlyList<HandSet> Sets);

public enum WinShape
{
    /// <summary>4 набори та пара (з урахуванням злиттів).</summary>
    Standard,

    /// <summary>Сім пар.</summary>
    SevenPairs,

    /// <summary>Тринадцять сиріт.</summary>
    ThirteenOrphans,
}
