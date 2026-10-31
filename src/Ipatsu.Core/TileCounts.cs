namespace Ipatsu.Core;

/// <summary>Кількість кісток кожного з 34 видів (до 4). Основа для аналізу руки.</summary>
public sealed class TileCounts
{
    private readonly int[] _counts = new int[TileKind.Count];

    public TileCounts()
    {
    }

    public TileCounts(IEnumerable<TileKind> kinds)
    {
        foreach (var kind in kinds)
        {
            Add(kind);
        }
    }

    public static TileCounts From(IEnumerable<Tile> tiles) => new(tiles.Select(t => t.Kind));

    /// <summary>Зручний запис для тестів: «123m 456p E E Wh».</summary>
    public static TileCounts Parse(string text) => new(TileKind.ParseMany(text));

    public int this[TileKind kind] => _counts[kind.Index];

    public int this[int index] => _counts[index];

    public int Total => _counts.Sum();

    public void Add(TileKind kind)
    {
        if (_counts[kind.Index] >= Tile.CopiesPerKind)
        {
            throw new InvalidOperationException($"Не може бути більше 4 кісток {kind}.");
        }

        _counts[kind.Index]++;
    }

    public void Remove(TileKind kind)
    {
        if (_counts[kind.Index] == 0)
        {
            throw new InvalidOperationException($"Кістки {kind} немає.");
        }

        _counts[kind.Index]--;
    }

    public TileCounts Clone()
    {
        var copy = new TileCounts();
        _counts.CopyTo(copy._counts, 0);
        return copy;
    }

    /// <summary>Усі кістки (кожен вид повторюється стільки разів, скільки є) у порядку індексів.</summary>
    public IEnumerable<TileKind> Kinds()
    {
        for (var i = 0; i < TileKind.Count; i++)
        {
            for (var n = 0; n < _counts[i]; n++)
            {
                yield return TileKind.FromIndex(i);
            }
        }
    }

    internal int[] ToArray() => (int[])_counts.Clone();
}
