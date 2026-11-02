namespace Ipatsu.Core;

/// <summary>
/// Д1b. Бот, що скидає кістку, після якої рука найближча до тенпай (мінімальний шантен);
/// при рівності — з найбільшою кількістю кісток, що наближають руку (укесіре), далі — не червону п'ятірку.
/// Укесіре рахується лише для кісток, що можуть зв'язатися з рукою (та самі й сусідні ±2 в масті). Рон і Цумо бере завжди; не краде і не оголошує Риити (це Д1c).
/// </summary>
public sealed class ShantenBot : IBot
{
    private readonly Random _random;

    public ShantenBot(Random? random = null) => _random = random ?? new Random();

    public bool ShouldTsumo(Round round, int seat) => true;

    public Reaction ChooseReaction(Round round, int seat) =>
        round.GetReactionOptions(seat).CanRon ? Reaction.Ron : Reaction.Pass;

    public Tile ChooseDiscard(Round round, int seat)
    {
        var player = round.Players[seat];
        if (round.MustDiscardDrawnTile && player.LastDraw is { } drawn)
        {
            return drawn;
        }

        var meldCount = player.Melds.Count;
        var visible = VisibleCounts(round, seat);
        var hand = TileCounts.From(player.Hand);

        // Крок 1: шантен для кожного можливого скиду (дешево).
        var shantenByKind = new List<(TileKind Kind, int Shanten)>();
        foreach (var kind in hand.Kinds().ToList())
        {
            hand.Remove(kind);
            shantenByKind.Add((kind, HandAnalyzer.Shanten(hand, meldCount)));
            hand.Add(kind);
        }

        // Крок 2: укесіре (дорого) лише для скидів з мінімальним шантеном.
        var bestShanten = shantenByKind.Min(x => x.Shanten);
        var best = new List<Tile>();
        var bestUkeire = -1;
        foreach (var (kind, shanten) in shantenByKind.Where(x => x.Shanten == bestShanten))
        {
            hand.Remove(kind);
            var ukeire = Ukeire(hand, meldCount, shanten, visible, RelevantKinds(hand));
            hand.Add(kind);

            if (ukeire < bestUkeire)
            {
                continue;
            }

            if (ukeire > bestUkeire)
            {
                best.Clear();
                bestUkeire = ukeire;
            }

            best.AddRange(player.Hand.Where(t => t.Kind == kind));
        }

        var plain = best.Where(t => !t.IsRed).ToList();
        var pool = plain.Count > 0 ? plain : best;
        return pool[_random.Next(pool.Count)];
    }

    /// <summary>Види кісток, що можуть зв'язатися з рукою: ті самі та сусідні ±2 у масті.</summary>
    private static bool[] RelevantKinds(TileCounts hand)
    {
        var relevant = new bool[TileKind.Count];
        foreach (var kind in hand.Kinds())
        {
            relevant[kind.Index] = true;
            if (!kind.IsNumbered)
            {
                continue;
            }

            for (var d = -2; d <= 2; d++)
            {
                var value = kind.Value + d;
                if (value >= 1 && value <= kind.Suit.ValueCount())
                {
                    relevant[new TileKind(kind.Suit, value).Index] = true;
                }
            }
        }

        return relevant;
    }

    /// <summary>Скільки кісток у стіні/руках інших ще можуть наблизити руку (за видимою інформацією).</summary>
    private static int Ukeire(TileCounts hand13, int meldCount, int shanten, int[] visible, bool[] relevant)
    {
        var total = 0;
        for (var i = 0; i < TileKind.Count; i++)
        {
            var left = Tile.CopiesPerKind - visible[i];
            if (left <= 0)
            {
                continue;
            }

            if (!relevant[i])
            {
                continue;
            }

            var kind = TileKind.FromIndex(i);
            hand13.Add(kind);
            if (HandAnalyzer.Shanten(hand13, meldCount) < shanten)
            {
                total += left;
            }

            hand13.Remove(kind);
        }

        return total;
    }

    /// <summary>Кістки, які бачить гравець: своя рука, усі скиди та злиття.</summary>
    private static int[] VisibleCounts(Round round, int seat)
    {
        var visible = new int[TileKind.Count];
        foreach (var tile in round.Players[seat].Hand)
        {
            visible[tile.Kind.Index]++;
        }

        foreach (var p in round.Players)
        {
            foreach (var d in p.Discards.Where(d => !d.Called))
            {
                visible[d.Tile.Kind.Index]++;
            }

            foreach (var meld in p.Melds)
            {
                foreach (var tile in meld.Tiles)
                {
                    visible[tile.Kind.Index]++;
                }
            }
        }

        return visible;
    }
}