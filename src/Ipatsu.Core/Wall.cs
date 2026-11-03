namespace Ipatsu.Core;

/// <summary>
/// Стіна: 136 перемішаних кісток. Останні 14 утворюють мертву стіну:
/// 4 кістки для добору після Кану, 5 індикаторів дори й 5 індикаторів ура-дори.
/// Решта 122 — жива стіна, з якої гравці беруть кістки.
/// </summary>
public sealed class Wall
{
    public const int DeadWallSize = 14;
    public const int LiveWallSize = Tile.Count - DeadWallSize;
    public const int MaxRinshanTiles = 4;
    public const int MaxDoraIndicators = 5;

    private readonly Tile[] _tiles;
    private int _nextLive;
    private int _liveEnd = LiveWallSize;
    private int _rinshanDrawn;
    private int _revealedDora = 1;

    public Wall(IEnumerable<Tile> tiles, Random random)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(random);

        _tiles = tiles.ToArray();
        if (_tiles.Length != Tile.Count || _tiles.Select(t => t.Id).Distinct().Count() != Tile.Count)
        {
            throw new ArgumentException("Для стіни потрібно рівно 136 різних кісток.", nameof(tiles));
        }

        Shuffle(_tiles, random);
    }

    /// <summary>Створює нову перемішану стіну. Однаковий seed дає однаковий порядок кісток.</summary>
    public static Wall CreateShuffled(int? seed = null, bool redFives = false)
    {
        var random = seed is { } s ? new Random(s) : new Random();
        return new Wall(TileSet.CreateFullSet(redFives), random);
    }

    /// <summary>Скільки кісток ще можна взяти з живої стіни.</summary>
    public int RemainingLive => _liveEnd - _nextLive;

    public bool IsExhausted => RemainingLive == 0;

    /// <summary>Скільки разів брали кістку з мертвої стіни після Кану.</summary>
    public int RinshanDrawn => _rinshanDrawn;

    /// <summary>
    /// Підлаштовує порядок стіни до роздачі: кістки з позиції <paramref name="position"/> (рахуючи від наступної до
    /// добору) стають заданих видів. Кожна потрібна кістка береться з іншого місця стіни, тож набір лишається повним.
    /// </summary>
    public void Arrange(int position, IReadOnlyList<TileKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        var start = _nextLive + position;
        if (position < 0 || start + kinds.Count > _liveEnd)
        {
            throw new ArgumentOutOfRangeException(nameof(position), "Діапазон виходить за межі живої стіни.");
        }

        for (var i = 0; i < kinds.Count; i++)
        {
            var target = start + i;
            var source = -1;
            for (var j = 0; j < _tiles.Length; j++)
            {
                if (_tiles[j].Kind == kinds[i] && (j < start || j >= target))
                {
                    source = j;
                    if (j == target)
                    {
                        break;
                    }
                }
            }

            if (source < 0)
            {
                throw new ArgumentException($"У стіні немає кістки {kinds[i]}.", nameof(kinds));
            }

            (_tiles[target], _tiles[source]) = (_tiles[source], _tiles[target]);
        }
    }

    /// <summary>Узяти кістку з живої стіни (звичайний добір).</summary>
    public Tile DrawLive()
    {
        if (IsExhausted)
        {
            throw new InvalidOperationException("Жива стіна закінчилась.");
        }

        return _tiles[_nextLive++];
    }

    /// <summary>Узяти кістку з мертвої стіни після Кану. Мертва стіна поповнюється з кінця живої.</summary>
    public Tile DrawRinshan()
    {
        if (_rinshanDrawn >= MaxRinshanTiles)
        {
            throw new InvalidOperationException("Усі 4 кістки для добору після Кану вже використані.");
        }

        if (IsExhausted)
        {
            throw new InvalidOperationException("Жива стіна закінчилась, Кан неможливий.");
        }

        var tile = _tiles[LiveWallSize + _rinshanDrawn];
        _rinshanDrawn++;
        _liveEnd--;
        return tile;
    }

    /// <summary>Відкрити наступний індикатор дори (при кожному оголошенні Кану).</summary>
    public void RevealNextDora()
    {
        if (_revealedDora >= MaxDoraIndicators)
        {
            throw new InvalidOperationException("Усі індикатори дори вже відкриті.");
        }

        _revealedDora++;
    }

    public int RevealedDoraCount => _revealedDora;

    /// <summary>Відкриті індикатори дори.</summary>
    public IReadOnlyList<Tile> DoraIndicators =>
        Enumerable.Range(0, _revealedDora).Select(i => _tiles[LiveWallSize + MaxRinshanTiles + i]).ToList();

    /// <summary>Індикатори ура-дори (по одному під кожним відкритим індикатором дори).</summary>
    public IReadOnlyList<Tile> UraDoraIndicators =>
        Enumerable.Range(0, _revealedDora)
            .Select(i => _tiles[LiveWallSize + MaxRinshanTiles + MaxDoraIndicators + i])
            .ToList();

    /// <summary>Види кісток, які зараз є дорою.</summary>
    public IReadOnlyList<TileKind> DoraKinds =>
        DoraIndicators.Select(t => t.Kind.DoraFromIndicator()).ToList();

    /// <summary>Види кісток, які є ура-дорою (рахуються при перемозі з Риити).</summary>
    public IReadOnlyList<TileKind> UraDoraKinds =>
        UraDoraIndicators.Select(t => t.Kind.DoraFromIndicator()).ToList();

    // Fisher–Yates
    private static void Shuffle(Tile[] tiles, Random random)
    {
        for (var i = tiles.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (tiles[i], tiles[j]) = (tiles[j], tiles[i]);
        }
    }
}
