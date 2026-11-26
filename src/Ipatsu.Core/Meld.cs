namespace Ipatsu.Core;

/// Вид злиття: ти, пон, кан
public enum MeldKind
{
    Chi,
    Pon,
    Kan,
}
/// Злиття — набір, виставлений у зону справа від руки. Розібрати його вже не можна.
public sealed record Meld(MeldKind Kind, IReadOnlyList<Tile> Tiles, bool IsOpen, int? FromSeat = null, Tile? CalledTile = null);

/// Кістка у скиді гравця
public sealed class Discard
{
    public Discard(Tile tile)
    {
        Tile = tile;
    }
    public Tile Tile { get; }
    /// Кістку забрали для злиття
    public bool Called { get; internal set; }
    /// Кістка, якою оголошено Риити
    public bool IsRiichiDeclaration { get; internal set; }
}
