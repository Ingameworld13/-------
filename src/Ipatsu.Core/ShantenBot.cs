namespace Ipatsu.Core;

/// <summary>
/// Д1b. Бот, що скидає кістку, після якої рука найближча до тенпай (мінімальний шантен);
/// при рівності — з найбільшою кількістю кісток, що наближають руку (укесіре), далі — не червону п'ятірку.
/// Укесіре рахується лише для кісток, що можуть зв'язатися з рукою (та самі й сусідні ±2 в масті). Рон і Цумо бере завжди. Д1c: Пон на яку-хай, Ти/Пон лише для Тянян (куітан), закритий Кан без погіршення шантену, Риити при ≥2 видимих очікуваннях; відкритий Кан і Кан з Пона не оголошує.
/// </summary>
public sealed class ShantenBot : IBot
{
    private readonly Random _random;
    private readonly ShantenBotOptions _options;

    /// <param name="random">Джерело випадковості (для відтворюваних тестів).</param>
    /// <param name="options">Рівень складності: помилки, захист, злиття, Риити; за замовчуванням — «середній».</param>
    public ShantenBot(Random? random = null, ShantenBotOptions? options = null)
    {
        _random = random ?? new Random();
        _options = options ?? new ShantenBotOptions();
    }

    public bool ShouldTsumo(Round round, int seat) => true;

    /// <summary>
    /// Рон — завжди. Пон — на яку-хай (дракон, вітер раунду/місця), якщо шантен не гіршає. Ти/Пон на Тянян — лише якщо
    /// увімкнено куітан, уся рука з простих кісток і шантен покращується. Відкритий Кан — ніколи.
    /// </summary>
    public Reaction ChooseReaction(Round round, int seat)
    {
        var options = round.GetReactionOptions(seat);
        if (options.CanRon)
        {
            return Reaction.Ron;
        }

        // Легкий бот не краде; важкий не краде, коли хтось у Риити (захист).
        if (!_options.UseCalls || (_options.Defensive && Threats(round, seat).Count > 0))
        {
            return Reaction.Pass;
        }

        var player = round.Players[seat];
        if (player.IsRiichi || round.LastDiscard is not { } last)
        {
            return Reaction.Pass;
        }

        var called = last.Tile.Kind;
        var hand = TileCounts.From(player.Hand);
        var meldCount = player.Melds.Count;
        var before = HandAnalyzer.Shanten(hand, meldCount);
        var tanyao = IsTanyaoHand(round, player, hand) && called.IsSimple;

        if (options.CanPon)
        {
            var yakuhai = called.Suit == Suit.Dragon || called == round.RoundWind || called == round.SeatWind(seat);
            var after = ShantenAfterCall(hand, meldCount, called, called);
            if ((yakuhai && after <= before) || (tanyao && after < before))
            {
                return Reaction.Pon;
            }
        }

        if (tanyao)
        {
            Reaction? bestChi = null;
            var bestAfter = before;
            foreach (var option in options.Chi)
            {
                var after = ShantenAfterCall(hand, meldCount, option.A, option.B);
                if (after < bestAfter)
                {
                    bestAfter = after;
                    bestChi = Reaction.Chi(option.A, option.B);
                }
            }

            if (bestChi is not null)
            {
                return bestChi;
            }
        }

        return Reaction.Pass;
    }

    /// <summary>
    /// Закритий Кан у свій хід — лише без Риити і якщо шантен не гіршає. Кан з Пона не оголошується.
    /// </summary>
    public TileKind? ChooseKan(Round round, int seat)
    {
        var player = round.Players[seat];
        if (player.IsRiichi || !_options.UseCalls)
        {
            return null;
        }

        var options = round.ClosedKanOptions();
        if (options.Count == 0)
        {
            return null;
        }

        var hand = TileCounts.From(player.Hand);
        var meldCount = player.Melds.Count;
        var current = BestDiscardShanten(hand, meldCount);
        foreach (var kind in options)
        {
            var after = hand.Clone();
            for (var i = 0; i < 4; i++)
            {
                after.Remove(kind);
            }

            if (HandAnalyzer.Shanten(after, meldCount + 1) <= current)
            {
                return kind;
            }
        }

        return null;
    }

    /// <summary>
    /// Риити, якщо можна: серед дозволених скидів береться той, після якого лишається найбільше кісток для виграшу
    /// (за видимою інформацією); якщо їх менше двох — грає закрито без Риити.
    /// </summary>
    public Tile? ChooseRiichi(Round round, int seat)
    {
        var options = round.RiichiOptions();
        if (!_options.UseRiichi || options.Count == 0)
        {
            return null;
        }

        var visible = VisibleCounts(round, seat);
        TileKind? bestKind = null;
        var bestLeft = 1;
        foreach (var (kind, waits) in options)
        {
            var left = waits.Sum(w => Math.Max(0, Tile.CopiesPerKind - visible[w.Index]));
            if (left > bestLeft)
            {
                bestLeft = left;
                bestKind = kind;
            }
        }

        if (bestKind is not { } chosen)
        {
            return null;
        }

        var hand = round.Players[seat].Hand;
        return hand.Where(t => t.Kind == chosen).OrderBy(t => t.IsRed).First();
    }

    public Tile ChooseDiscard(Round round, int seat)
    {
        var player = round.Players[seat];
        if (round.MustDiscardDrawnTile && player.LastDraw is { } drawn)
        {
            return drawn;
        }

        // Легкий рівень: іноді скидає випадкову кістку.
        if (_options.MistakeRate > 0 && _random.NextDouble() < _options.MistakeRate)
        {
            return player.Hand[_random.Next(player.Hand.Count)];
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

        // Важкий рівень: якщо хтось у Риити і рука ще далеко від тенпай — скидає безпечнішу кістку.
        if (_options.Defensive && bestShanten >= 1 && Threats(round, seat) is { Count: > 0 } threats
            && ChooseSafestDiscard(player, threats, shantenByKind, bestShanten, best, visible) is { } safe)
        {
            return safe;
        }

        var plain = best.Where(t => !t.IsRed).ToList();
        var pool = plain.Count > 0 ? plain : best;
        return pool[_random.Next(pool.Count)];
    }

    private static bool IsTanyaoHand(Round round, Player player, TileCounts hand) =>
        round.Kuitan &&
        hand.Kinds().All(k => k.IsSimple) &&
        player.Melds.All(m => m.Tiles.All(t => t.Kind.IsSimple));

    /// <summary>Найкращий шантен після виклику: прибрати з руки a і b, додати злиття, скинути найкращу кістку.</summary>
    private static int ShantenAfterCall(TileCounts hand, int meldCount, TileKind a, TileKind b)
    {
        var after = hand.Clone();
        after.Remove(a);
        after.Remove(b);
        return BestDiscardShanten(after, meldCount + 1);
    }

    private static int BestDiscardShanten(TileCounts hand, int meldCount)
    {
        var best = int.MaxValue;
        foreach (var kind in hand.Kinds().ToList())
        {
            hand.Remove(kind);
            best = Math.Min(best, HandAnalyzer.Shanten(hand, meldCount));
            hand.Add(kind);
        }

        return best;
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

    private static List<Player> Threats(Round round, int seat) =>
        round.Players.Where(p => p.Seat != seat && p.IsRiichi).ToList();

    /// <summary>
    /// Захист: у 1-шантені тисне, якщо ефективний скид відносно безпечний; у 2+ — шукає найбезпечнішу кістку.
    /// Повертає null, якщо звичайний (ефективний) скид уже найбезпечніший або безпечної альтернативи немає.
    /// </summary>
    private static Tile? ChooseSafestDiscard(
        Player player,
        List<Player> threats,
        List<(TileKind Kind, int Shanten)> shantenByKind,
        int bestShanten,
        List<Tile> efficient,
        int[] visible)
    {
        var efficientDanger = efficient.Count == 0 ? int.MaxValue : efficient.Min(t => Danger(t.Kind, threats, visible));
        if (bestShanten == 1 && efficientDanger <= 3)
        {
            return null;
        }

        var safer = shantenByKind
            .Select(x => (x.Kind, x.Shanten, Danger: Danger(x.Kind, threats, visible)))
            .Where(x => x.Danger < efficientDanger)
            .OrderBy(x => x.Danger)
            .ThenBy(x => x.Shanten)
            .ToList();
        if (safer.Count == 0)
        {
            return null;
        }

        return player.Hand.Where(t => t.Kind == safer[0].Kind).OrderBy(t => t.IsRed).First();
    }

    /// <summary>
    /// Оцінка небезпеки кістки (0 — безпечна): вже скидалася тим гравцем — 0; честь, яку вже видно тричі, — 1;
    /// інакше честь 3, крайня 4, 2/8 — 5, середні числа — 6. Береться найгірша за усіма загрозами.
    /// </summary>
    private static int Danger(TileKind kind, IEnumerable<Player> threats, int[] visible)
    {
        var worst = 0;
        foreach (var threat in threats)
        {
            int danger;
            if (threat.Discards.Any(d => d.Tile.Kind == kind))
            {
                danger = 0;
            }
            else if (kind.IsHonor)
            {
                danger = visible[kind.Index] >= 3 ? 1 : 3;
            }
            else if (kind.IsTerminal)
            {
                danger = 4;
            }
            else
            {
                danger = kind.Value is 2 or 8 ? 5 : 6;
            }

            worst = Math.Max(worst, danger);
        }

        return worst;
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