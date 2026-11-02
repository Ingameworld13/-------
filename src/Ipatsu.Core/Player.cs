namespace Ipatsu.Core;

public enum PlayerKind
{
    Human,
    Bot,
}

/// <summary>Гравець за столом: рука, скид, злиття та очки.</summary>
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

    /// <summary>Місце за столом 0..3. Хід іде за зростанням номера місця.</summary>
    public int Seat { get; }

    public string Name { get; }

    public PlayerKind Kind { get; }

    public bool IsHuman => Kind == PlayerKind.Human;

    public int Points { get; internal set; }

    /// <summary>Гравець оголосив Риити (рука заморожена).</summary>
    public bool IsRiichi { get; internal set; }

    /// <summary>Риити оголошено першим скидом, до будь-яких злиттів (Дабл-риити).</summary>
    public bool IsDoubleRiichi { get; internal set; }

    /// <summary>Іпацу ще можливий: після Риити не було злиттів і гравець ще не скидав наступну кістку.</summary>
    public bool IppatsuEligible { get; internal set; }

    /// <summary>Гравець пропустив можливий Рон і до свого наступного ходу виграти скидом не може.</summary>
    public bool TemporaryFuriten { get; internal set; }

    /// <summary>Остання взята кістка прийшла з мертвої стіни (після Кану).</summary>
    public bool LastDrawWasRinshan { get; internal set; }

    /// <summary>Рука (відсортована). Кількість кісток: 13, а після добору — 14.</summary>
    public IReadOnlyList<Tile> Hand => _hand;

    /// <summary>Остання взята зі стіни кістка (null, якщо після скиду або під час роздачі).</summary>
    public Tile? LastDraw { get; private set; }

    /// <summary>Скид — видимий усім.</summary>
    public IReadOnlyList<Discard> Discards => _discards;

    /// <summary>Злиття — видимі всім.</summary>
    public IReadOnlyList<Meld> Melds => _melds;

    /// <summary>Комбінація закрита, якщо немає відкритих злиттів (закритий кан не рахується).</summary>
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

    /// <summary>Приховані кістки руки у вигляді лічильників (для аналізу).</summary>
    public TileCounts ConcealedCounts() => TileCounts.From(_hand);

    /// <summary>Кістки, що лежать у злиттях.</summary>
    public TileCounts MeldedCounts() => new(_melds.SelectMany(m => m.Tiles).Select(t => t.Kind));

    /// <summary>Очищає руку, скид і злиття перед новим раундом (очки зберігаються).</summary>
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
