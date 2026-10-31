namespace Ipatsu.Core;

/// <summary>Вид злиття: ти (послідовність), пон (3 однакові), кан (4 однакові).</summary>
public enum MeldKind
{
    Chi,
    Pon,
    Kan,
}

/// <summary>
/// Злиття — набір, виставлений у зону справа від руки. Розібрати його вже не можна.
/// Закритий кан (<see cref="IsOpen"/> = false) не робить руку відкритою.
/// </summary>
/// <param name="Kind">Вид злиття.</param>
/// <param name="Tiles">Кістки набору (3 або 4).</param>
/// <param name="IsOpen">Чи відкрите злиття (зроблене крадіжкою).</param>
/// <param name="FromSeat">Місце гравця, в якого вкрадено кістку (для закритого кану — null).</param>
/// <param name="CalledTile">Вкрадена кістка (для закритого кану — null).</param>
public sealed record Meld(MeldKind Kind, IReadOnlyList<Tile> Tiles, bool IsOpen, int? FromSeat = null, Tile? CalledTile = null);

/// <summary>Кістка у скиді гравця.</summary>
public sealed class Discard
{
    public Discard(Tile tile)
    {
        Tile = tile;
    }

    public Tile Tile { get; }

    /// <summary>Кістку забрали для злиття (залишається у скиді, але позначена).</summary>
    public bool Called { get; internal set; }

    /// <summary>Кістка, якою оголошено Риити (кладеться боком).</summary>
    public bool IsRiichiDeclaration { get; internal set; }
}
