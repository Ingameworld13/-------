namespace Ipatsu.Core;

/// <summary>Конкретна кістка: вид, номер копії (0..3) і ознака червоної п'ятірки.</summary>
public readonly record struct Tile : IComparable<Tile>
{
    public const int CopiesPerKind = 4;
    public const int Count = TileKind.Count * CopiesPerKind;

    public TileKind Kind { get; }

    public int Copy { get; }

    /// <summary>Червона п'ятірка (акадора) — лише для числової п'ятірки.</summary>
    public bool IsRed { get; }

    public Tile(TileKind kind, int copy, bool isRed = false)
    {
        if (copy < 0 || copy >= CopiesPerKind)
        {
            throw new ArgumentOutOfRangeException(nameof(copy), copy, "Номер копії має бути 0..3.");
        }

        if (isRed && !(kind.IsNumbered && kind.Value == 5))
        {
            throw new ArgumentException("Червоною може бути тільки числова п'ятірка.", nameof(isRed));
        }

        Kind = kind;
        Copy = copy;
        IsRed = isRed;
    }

    /// <summary>Унікальний номер кістки 0..135.</summary>
    public int Id => (Kind.Index * CopiesPerKind) + Copy;

    public static Tile FromId(int id, bool isRed = false)
    {
        if ((uint)id >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Id має бути в діапазоні 0..135.");
        }

        return new Tile(TileKind.FromIndex(id / CopiesPerKind), id % CopiesPerKind, isRed);
    }

    public int CompareTo(Tile other)
    {
        var byKind = Kind.CompareTo(other.Kind);
        return byKind != 0 ? byKind : Copy.CompareTo(other.Copy);
    }

    public override string ToString() => IsRed ? $"{Kind}r" : Kind.ToString();
}
