namespace Ipatsu.Core;

public enum SetType
{
    /// Ті
    Sequence,
    /// Пон
    Triplet,
}

public readonly record struct HandSet(SetType Type, TileKind First)
{
    public override string ToString() => Type == SetType.Triplet
        ? $"{First}{First}{First}"
        : $"{First}-{new TileKind(First.Suit, First.Value + 1)}-{new TileKind(First.Suit, First.Value + 2)}";
}

public sealed record HandDecomposition(TileKind Pair, IReadOnlyList<HandSet> Sets);

public enum WinShape
{
    /// 4 набори та пара
    Standard,

    /// Сім пар
    SevenPairs,

    /// Тринадцять сиріт
    ThirteenOrphans,
}
