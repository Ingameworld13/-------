namespace Ipatsu.Core;

public enum PlayerKind
{
    Human,
    Bot,
}

/// Гравець за столом: рука, скид, злиття та очки
public sealed class Player
{
    private readonly List<Tile> _hand = new();
    private readonly List<Discard> _discards = new();
    private readonly List<Meld> _melds = new();

    public Player(int seat, string name, PlayerKind kind, int points)
    {
        if (seat is < 0 or >= Round.PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(seat), seat, "Місце має бути 0..3.");
        }

        Seat = seat;
        Name = name;
        Kind = kind;
        Points = points;
    }

    /// Місце за столом 0..3. Хід іде за зростанням номера місця.
    public int Seat { get; }

    public string Name { get; }

    public PlayerKind Kind { get; }

    public bool IsHuman => Kind == PlayerKind.Human;

    public int Points { get; internal set; }
    /// Гравець оголосив Риити
    public bool IsRiichi { get; internal set; }
    /// Риити оголошено першим скидом, до будь-яких злиттів
    public bool IsDoubleRiichi { get; internal set; }
    /// Іпацу ще можливий: після Риити не було злиттів і гравець ще не скидав наступну кістку
    public bool IppatsuEligible { get; internal set; }
    /// Гравець пропустив можливий Рон і до свого наступного ходу виграти скидом не може
    public bool TemporaryFuriten { get; internal set; }
    /// Остання взята кістка прийшла з мертвої стіни (після Кану)
    public bool LastDrawWasRinshan { get; internal set; }
    /// Рука (відсортована). Кількість кісток: 13, а після добору — 14
    public IReadOnlyList<Tile> Hand => _hand;
    /// Остання взята зі стіни кістка (null, якщо після скиду або під час роздачі)
    public Tile? LastDraw { get; private set; }
    /// Скид — видимий усім
    public IReadOnlyList<Discard> Discards => _discards;
    /// Злиття — видимі всім
    public IReadOnlyList<Meld> Melds => _melds;
    /// Комбінація закрита, якщо немає відкритих злиттів
    public bool IsHandClosed => _melds.All(m => !m.IsOpen);

    public bool HasTile(Tile tile) => _hand.Any(t => t.Id == tile.Id);

    internal void Receive(Tile tile, bool isDraw)
    {
        _hand.Add(tile);
        _hand.Sort();
        LastDraw = isDraw ? tile : null;
        LastDrawWasRinshan = false;
    }

    internal Discard DiscardFromHand(Tile tile)
    {
        var index = _hand.FindIndex(t => t.Id == tile.Id);
        if (index < 0)
        {
            throw new ArgumentException($"Кістки {tile} немає в руці гравця {Name}.", nameof(tile));
        }

        var discard = new Discard(_hand[index]);
        _hand.RemoveAt(index);
        _discards.Add(discard);
        LastDraw = null;
        return discard;
    }

    internal void AddMeld(Meld meld) => _melds.Add(meld);

    internal void ReplaceMeld(Meld oldMeld, Meld newMeld)
    {
        var index = _melds.IndexOf(oldMeld);
        if (index < 0)
        {
            throw new ArgumentException("Такого злиття немає.", nameof(oldMeld));
        }

        _melds[index] = newMeld;
    }

    internal void RemoveTiles(IEnumerable<Tile> tiles)
    {
        foreach (var tile in tiles)
        {
            var index = _hand.FindIndex(t => t.Id == tile.Id);
            if (index < 0)
            {
                throw new ArgumentException($"Кістки {tile} немає в руці гравця {Name}.", nameof(tiles));
            }

            _hand.RemoveAt(index);
        }
    }

    /// Приховані кістки руки у вигляді лічильників
    public TileCounts ConcealedCounts() => TileCounts.From(_hand);

    /// Кістки, що лежать у злиттях
    public TileCounts MeldedCounts() => new(_melds.SelectMany(m => m.Tiles).Select(t => t.Kind));

    /// Очищає руку, скид і злиття перед новим раундом
    internal void ResetForRound()
    {
        _hand.Clear();
        _discards.Clear();
        _melds.Clear();
        IsRiichi = false;
        IsDoubleRiichi = false;
        IppatsuEligible = false;
        TemporaryFuriten = false;
        LastDraw = null;
    }
}
