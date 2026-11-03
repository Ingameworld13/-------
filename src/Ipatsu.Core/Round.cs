namespace Ipatsu.Core;

public enum TurnPhase
{
    /// <summary>Поточний гравець має взяти кістку зі стіни.</summary>
    Draw,

    /// <summary>Поточний гравець має скинути кістку (або оголосити Кан / Цумо).</summary>
    Discard,

    /// <summary>Інші гравці вирішують, чи реагувати на скинуту кістку (Ти, Пон, Кан, Рон).</summary>
    Reaction,

    /// <summary>Раунд завершено.</summary>
    Ended,
}

/// <summary>
/// Один раунд: роздача, черга ходу, добір, скид, крадіжки (Ти, Пон, Кан) та закінчення.
/// Перемога Рон/Цумо підключається через <see cref="RonEvaluator"/> і <see cref="EndWithWin"/>.
/// </summary>
public sealed class Round
{
    public const int PlayerCount = 4;
    public const int HandSize = 13;

    private readonly Random _random;
    private readonly Dictionary<int, ReactionOptions> _pending = new();
    private readonly Dictionary<int, Reaction> _submitted = new();
    private bool _dealt;

    public Round(IReadOnlyList<Player> players, Wall wall, int dealerSeat, TileKind roundWind, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(wall);

        if (players.Count != PlayerCount || players.Select((p, i) => p.Seat == i).Contains(false))
        {
            throw new ArgumentException("Потрібно 4 гравці, розташованих за місцями 0..3.", nameof(players));
        }

        if (dealerSeat is < 0 or >= PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(dealerSeat));
        }

        if (roundWind.Suit != Suit.Wind)
        {
            throw new ArgumentException("Вітер раунду має бути кісткою вітру.", nameof(roundWind));
        }

        Players = players;
        Wall = wall;
        DealerSeat = dealerSeat;
        RoundWind = roundWind;
        CurrentSeat = dealerSeat;
        Phase = TurnPhase.Draw;
        _random = random ?? new Random();
        RonEvaluator = (round, seat) => round.CanRonSeat(seat);
    }

    public IReadOnlyList<Player> Players { get; }

    public Wall Wall { get; }

    public int DealerSeat { get; }

    public TileKind RoundWind { get; }

    public int CurrentSeat { get; private set; }

    public TurnPhase Phase { get; private set; }

    public RoundResult? Result { get; private set; }

    public bool IsEnded => Phase == TurnPhase.Ended;

    public Player CurrentPlayer => Players[CurrentSeat];

    /// <summary>Остання скинута кістка та місце гравця, який її скинув.</summary>
    public Discard? LastDiscard { get; private set; }

    public int? LastDiscardSeat { get; private set; }

    /// <summary>
    /// Перевірка, чи може гравець (місце) оголосити Рон на <see cref="LastDiscard"/> (повна рука + хоча б одне яку).
    /// Якщо не задано, Рон недоступний. Підключається правилами перемоги.
    /// </summary>
    public Func<Round, int, bool>? RonEvaluator { get; set; }

    /// <summary>Гравці, які можуть відреагувати на останній скид, і їхні варіанти (фаза Reaction).</summary>
    public IReadOnlyDictionary<int, ReactionOptions> PendingReactions => _pending;

    public bool IsDealer(int seat) => seat == DealerSeat;

    /// <summary>Вітер гравця: дилер — схід, далі за ходом гри південь, захід, північ.</summary>
    public TileKind SeatWind(int seat)
    {
        CheckSeat(seat);
        return new TileKind(Suit.Wind, ((seat - DealerSeat + PlayerCount) % PlayerCount) + 1);
    }

    /// <summary>Наступний за ходом гравець.</summary>
    public static int NextSeat(int seat) => (seat + 1) % PlayerCount;

    /// <summary>Гравець ліворуч — той, хто ходить безпосередньо перед вами. Тільки в нього можна красти кістку для Ти.</summary>
    public static int LeftOf(int seat) => (seat + PlayerCount - 1) % PlayerCount;

    // ---------- Роздача, добір, скид ----------

    /// <summary>Роздача: по 13 кісток кожному (починаючи з дилера), дилер бере 14-ту й ходить першим.</summary>
    public void Deal()
    {
        if (_dealt)
        {
            throw new InvalidOperationException("Роздача вже виконана.");
        }

        for (var i = 0; i < PlayerCount; i++)
        {
            var player = Players[(DealerSeat + i) % PlayerCount];
            for (var n = 0; n < HandSize; n++)
            {
                player.Receive(Wall.DrawLive(), isDraw: false);
            }
        }

        _dealt = true;
        CurrentSeat = DealerSeat;
        Players[DealerSeat].Receive(Wall.DrawLive(), isDraw: true);
        Phase = TurnPhase.Discard;
    }

    /// <summary>Починає раунд з уже підготовленими руками (для тестів і відновлення збережених партій).</summary>
    internal void StartFromPreparedHands(int currentSeat, TurnPhase phase)
    {
        _dealt = true;
        CurrentSeat = currentSeat;
        Phase = phase;
    }

    /// <summary>Поточний гравець бере кістку зі стіни.</summary>
    public Tile Draw()
    {
        RequireDealt();
        RequirePhase(TurnPhase.Draw);

        var tile = Wall.DrawLive();
        CurrentPlayer.Receive(tile, isDraw: true);
        // Після Риити пропущений Рон діє до кінця раунду (постійна фурітен); інакше — лише до власного ходу.
        if (!CurrentPlayer.IsRiichi)
        {
            CurrentPlayer.TemporaryFuriten = false;
        }

        Phase = TurnPhase.Discard;
        return tile;
    }

    /// <summary>
    /// Поточний гравець скидає кістку. Далі або відкривається вікно реакції (Ти, Пон, Кан, Рон),
    /// або, якщо ніхто не може відреагувати, хід переходить далі (чи нічия, якщо стіна порожня).
    /// </summary>
    public Discard DiscardTile(Tile tile)
    {
        RequireDealt();
        RequirePhase(TurnPhase.Discard);

        var discardSeat = CurrentSeat;
        var discard = DiscardFromCurrent(tile, declaring: false);
        LastDiscard = discard;
        LastDiscardSeat = discardSeat;
        BeginReactions();
        return discard;
    }

    /// <summary>
    /// Передати хід гравцеві без добору (він скидає одразу). Скасовує вікно реакції.
    /// </summary>
    public void TurnTo(int seat)
    {
        RequireDealt();
        CheckSeat(seat);
        if (IsEnded)
        {
            throw new InvalidOperationException("Раунд уже завершено.");
        }

        ClearReactions();
        CurrentSeat = seat;
        Phase = TurnPhase.Discard;
    }

    // ---------- Риити ----------

    /// <summary>Ставка Риити (очки).</summary>
    public const int RiichiStake = 1000;

    /// <summary>Для оголошення Риити в живій стіні має лишатися щонайменше стільки кісток.</summary>
    public const int MinWallForRiichi = 4;

    private int? _pendingRiichiSeat;
    private bool _pendingRiichiIsDouble;

    /// <summary>Кількість ставок Риити на столі (по 1000). Переможець забирає їх, при нічиї вони зникають.</summary>
    public int RiichiSticks { get; private set; }

    /// <summary>Чи було в цьому раунді хоч одне злиття (Ти, Пон, Кан) — потрібно для Дабл-риити та Іпацу.</summary>
    public bool AnyCallMade { get; private set; }

    /// <summary>
    /// Скиди, після яких можна оголосити Риити, і кістки, на які тоді чекатимуть.
    /// Умови: закрита рука, тенпай після скиду, щонайменше 1000 очок, у стіні лишається щонайменше 4 кістки.
    /// Рішення замовника: скид, після якого усі очікувані кістки вже вичерпані (всі 4 копії видно), для Риити заборонений.
    /// </summary>
    public IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> RiichiOptions()
    {
        var none = new Dictionary<TileKind, IReadOnlyList<TileKind>>();
        if (!_dealt || Phase != TurnPhase.Discard)
        {
            return none;
        }

        var player = CurrentPlayer;
        if (player.IsRiichi || !player.IsHandClosed || player.Points < RiichiStake ||
            Wall.RemainingLive < MinWallForRiichi)
        {
            return none;
        }

        // Мертве очікування (усі копії очікуваних кісток уже бачить гравець) — Рииті не дозволяємо.
        var visible = VisibleTileCounts(CurrentSeat);
        var live = new Dictionary<TileKind, IReadOnlyList<TileKind>>();
        foreach (var (discard, waits) in HandAnalyzer.TenpaiDiscards(player.ConcealedCounts(), player.Melds.Count, player.MeldedCounts()))
        {
            if (waits.Any(w => Tile.CopiesPerKind - visible[w.Index] > 0))
            {
                live[discard] = waits;
            }
        }

        return live;
    }

    /// <summary>
    /// Кістки, які бачить гравець <paramref name="seat"/>: своя рука, усі скиди (крім вкрадених — вони в злиттях),
    /// усі злиття і відкриті індикатори дори. Індекс масиву — <see cref="TileKind.Index"/>.
    /// </summary>
    public int[] VisibleTileCounts(int seat)
    {
        var visible = new int[TileKind.Count];
        foreach (var tile in Players[seat].Hand)
        {
            visible[tile.Kind.Index]++;
        }

        foreach (var p in Players)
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

        foreach (var indicator in Wall.DoraIndicators)
        {
            visible[indicator.Kind.Index]++;
        }

        return visible;
    }

    /// <summary>Скільки копій кістки гравець <paramref name="seat"/> ще не бачить (у стіні або в руках інших), 0..4.</summary>
    public int UnseenCount(int seat, TileKind kind) =>
        Math.Max(0, Tile.CopiesPerKind - VisibleTileCounts(seat)[kind.Index]);

    /// <summary>
    /// Оголосити Риити, скинувши кістку <paramref name="tile"/>. Ставка 1000 сплачується, лише якщо на цю кістку
    /// ніхто не оголосив Рон. Після Риити руку змінювати не можна.
    /// </summary>
    public Discard DeclareRiichi(Tile tile)
    {
        RequireDealt();
        RequirePhase(TurnPhase.Discard);

        var player = CurrentPlayer;
        if (!RiichiOptions().ContainsKey(tile.Kind) || !player.HasTile(tile))
        {
            throw new InvalidOperationException($"Риити зі скидом {tile} зараз неможливе.");
        }

        _pendingRiichiSeat = CurrentSeat;
        _pendingRiichiIsDouble = player.Discards.Count == 0 && !AnyCallMade;

        var discardSeat = CurrentSeat;
        var discard = DiscardFromCurrent(tile, declaring: true);
        LastDiscard = discard;
        LastDiscardSeat = discardSeat;
        BeginReactions();
        return discard;
    }

    /// <summary>Гравець у Риити мусить скидати щойно взяту кістку.</summary>
    public bool MustDiscardDrawnTile => _dealt && Phase == TurnPhase.Discard && CurrentPlayer.IsRiichi;

    private Discard DiscardFromCurrent(Tile tile, bool declaring)
    {
        var player = CurrentPlayer;
        if (player.IsRiichi)
        {
            if (player.LastDraw is not { } drawn || drawn.Id != tile.Id)
            {
                throw new InvalidOperationException("Після Риити можна скидати тільки щойно взяту кістку.");
            }

            player.IppatsuEligible = false;
        }

        var discard = player.DiscardFromHand(tile);
        discard.IsRiichiDeclaration = declaring;
        return discard;
    }

    private void FinalizePendingRiichi()
    {
        if (_pendingRiichiSeat is not { } seat)
        {
            return;
        }

        var player = Players[seat];
        player.IsRiichi = true;
        player.IsDoubleRiichi = _pendingRiichiIsDouble;
        player.IppatsuEligible = true;
        player.Points -= RiichiStake;
        RiichiSticks++;
        _pendingRiichiSeat = null;
    }

    /// <summary>Будь-яке злиття (навіть закритий Кан) знімає Іпацу в усіх гравців.</summary>
    private void NoteCallMade()
    {
        AnyCallMade = true;
        foreach (var player in Players)
        {
            player.IppatsuEligible = false;
        }
    }

    /// <summary>У Риити Кан дозволений, лише якщо це щойно взята кістка і очікування не змінюються.</summary>
    private static bool KanKeepsWaits(Player player, TileKind kind)
    {
        if (player.LastDraw is not { } drawn || drawn.Kind != kind)
        {
            return false;
        }

        var meldCount = player.Melds.Count;
        var melded = player.MeldedCounts();

        var before = player.ConcealedCounts();
        before.Remove(kind);
        var waitsBefore = HandAnalyzer.GetWaits(before, meldCount, melded);

        var after = player.ConcealedCounts();
        var meldedAfter = melded.Clone();
        for (var i = 0; i < 4; i++)
        {
            after.Remove(kind);
            meldedAfter.Add(kind);
        }

        var waitsAfter = HandAnalyzer.GetWaits(after, meldCount + 1, meldedAfter);
        return waitsBefore.Count > 0 && waitsBefore.SequenceEqual(waitsAfter);
    }

    // ---------- Реакції на скид ----------

    public ReactionOptions GetReactionOptions(int seat) =>
        _pending.TryGetValue(seat, out var options) ? options : ReactionOptions.None;

    /// <summary>
    /// Гравець обирає реакцію (у т. ч. Pass). Коли відповіли всі, хто може реагувати, реакції розв'язуються автоматично.
    /// </summary>
    public void SubmitReaction(int seat, Reaction reaction)
    {
        ArgumentNullException.ThrowIfNull(reaction);
        RequirePhase(TurnPhase.Reaction);

        if (!_pending.TryGetValue(seat, out var options))
        {
            throw new ArgumentException($"Гравець на місці {seat} не може реагувати на цей скид.", nameof(seat));
        }

        if (_submitted.ContainsKey(seat))
        {
            throw new InvalidOperationException($"Гравець на місці {seat} уже відповів.");
        }

        if (!options.Allows(reaction))
        {
            throw new ArgumentException($"Дія {reaction.Type} зараз недоступна.", nameof(reaction));
        }

        _submitted[seat] = reaction;
        if (_submitted.Count == _pending.Count)
        {
            ResolveReactions();
        }
    }

    /// <summary>
    /// Розв'язує реакції за пріоритетом Рон &gt; Пон/Кан &gt; Ти. Хто не встиг відповісти (таймер), той пасує.
    /// Кілька Рон: перевага гравцеві-людині, якщо він встиг оголосити; інакше переможець визначається випадково.
    /// </summary>
    public void ResolveReactions()
    {
        RequirePhase(TurnPhase.Reaction);

        var discarderSeat = LastDiscardSeat!.Value;
        var tile = LastDiscard!.Tile;
        var claims = _submitted
            .Where(kv => kv.Value.Type != ReactionType.Pass)
            .OrderBy(kv => (kv.Key - discarderSeat + PlayerCount) % PlayerCount)
            .ToList();
        var ronCapable = _pending.Where(kv => kv.Value.CanRon).Select(kv => kv.Key).ToList();
        ClearReactions();

        var rons = claims.Where(c => c.Value.Type == ReactionType.Ron).Select(c => c.Key).ToList();
        if (rons.Count > 0)
        {
            var humans = rons.Where(s => Players[s].IsHuman).ToList();
            var winner = humans.Count > 0 ? humans[0] : rons[_random.Next(rons.Count)];
            EndWithWin(winner, discarderSeat, tile, EvaluateWin(winner, isTsumo: false, tile));
            return;
        }

        // Хто міг оголосити Рон, але не зробив цього, до свого наступного ходу виграти скидом не може.
        foreach (var seat in ronCapable)
        {
            Players[seat].TemporaryFuriten = true;
        }

        var strong = claims.FirstOrDefault(c => c.Value.Type is ReactionType.Pon or ReactionType.Kan);
        if (strong.Value is not null)
        {
            ExecuteCall(strong.Key, strong.Value);
            return;
        }

        var chi = claims.FirstOrDefault(c => c.Value.Type == ReactionType.Chi);
        if (chi.Value is not null)
        {
            ExecuteCall(chi.Key, chi.Value);
            return;
        }

        AdvanceAfterDiscard();
    }

    private void BeginReactions()
    {
        ClearReactions();
        var discarderSeat = LastDiscardSeat!.Value;
        for (var seat = 0; seat < PlayerCount; seat++)
        {
            if (seat == discarderSeat)
            {
                continue;
            }

            var options = BuildOptions(seat, discarderSeat);
            if (options.Any)
            {
                _pending[seat] = options;
            }
        }

        if (_pending.Count > 0)
        {
            Phase = TurnPhase.Reaction;
        }
        else
        {
            AdvanceAfterDiscard();
        }
    }

    private ReactionOptions BuildOptions(int seat, int discarderSeat)
    {
        var kind = LastDiscard!.Tile.Kind;
        var counts = Players[seat].ConcealedCounts();
        var chi = new List<ChiOption>();
        var canPon = false;
        var canKan = false;

        // Після останньої кістки зі стіни, а також проти гравця в Риити, красти заборонено — залишається тільки Рон.
        var canCall = !Wall.IsExhausted && !Players[seat].IsRiichi;
        if (canCall)
        {
            if (seat == NextSeat(discarderSeat))
            {
                chi = ChiOptions(counts, kind);
            }

            canPon = counts[kind] >= 2;
            canKan = counts[kind] >= 3 && CanDrawRinshan;
        }

        var canRon = RonEvaluator?.Invoke(this, seat) ?? false;
        return new ReactionOptions(chi, canPon, canKan, canRon);
    }

    private static List<ChiOption> ChiOptions(TileCounts hand, TileKind discarded)
    {
        var options = new List<ChiOption>();
        if (!discarded.IsNumbered)
        {
            return options;
        }

        var v = discarded.Value;
        foreach (var (a, b) in new[] { (v - 2, v - 1), (v - 1, v + 1), (v + 1, v + 2) })
        {
            if (a < 1 || b > 9)
            {
                continue;
            }

            var kindA = new TileKind(discarded.Suit, a);
            var kindB = new TileKind(discarded.Suit, b);
            if (hand[kindA] > 0 && hand[kindB] > 0)
            {
                options.Add(new ChiOption(kindA, kindB));
            }
        }

        return options;
    }

    private void ExecuteCall(int seat, Reaction reaction)
    {
        FinalizePendingRiichi();
        var claimer = Players[seat];
        claimer.TemporaryFuriten = false;
        var discard = LastDiscard!;
        var called = discard.Tile;
        List<Tile> own;
        MeldKind kind;

        switch (reaction.Type)
        {
            case ReactionType.Chi:
                own = new List<Tile>
                {
                    PickTiles(claimer, reaction.A!.Value, 1)[0],
                    PickTiles(claimer, reaction.B!.Value, 1)[0],
                };
                kind = MeldKind.Chi;
                break;
            case ReactionType.Pon:
                own = PickTiles(claimer, called.Kind, 2);
                kind = MeldKind.Pon;
                break;
            case ReactionType.Kan:
                own = PickTiles(claimer, called.Kind, 3);
                kind = MeldKind.Kan;
                break;
            default:
                throw new InvalidOperationException($"Дія {reaction.Type} не є крадіжкою.");
        }

        claimer.RemoveTiles(own);
        discard.Called = true;
        var tiles = own.Append(called).OrderBy(t => t).ToList();
        claimer.AddMeld(new Meld(kind, tiles, IsOpen: true, FromSeat: LastDiscardSeat, CalledTile: called));
        NoteCallMade();

        CurrentSeat = seat;
        Phase = TurnPhase.Discard;
        if (kind == MeldKind.Kan)
        {
            DrawRinshanFor(claimer);
        }
    }

    // ---------- Кан зі свого ходу ----------

    private bool CanDrawRinshan => Wall.RinshanDrawn < Wall.MaxRinshanTiles && !Wall.IsExhausted;

    private bool CanDeclareKanNow =>
        _dealt && Phase == TurnPhase.Discard && CurrentPlayer.LastDraw is not null && CanDrawRinshan;

    /// <summary>Закритий Кан: у руці є 4 однакові кістки (тільки після добору в свій хід).</summary>
    public IReadOnlyList<TileKind> ClosedKanOptions()
    {
        if (!CanDeclareKanNow)
        {
            return Array.Empty<TileKind>();
        }

        var counts = CurrentPlayer.ConcealedCounts();
        var fours = TileKind.All().Where(k => counts[k] == 4);
        var player = CurrentPlayer;
        return player.IsRiichi
            ? fours.Where(k => KanKeepsWaits(player, k)).ToList()
            : fours.ToList();
    }

    /// <summary>Кан з Пона: є відкритий Пон і четверта така сама кістка в руці.</summary>
    public IReadOnlyList<TileKind> AddedKanOptions()
    {
        if (!CanDeclareKanNow)
        {
            return Array.Empty<TileKind>();
        }

        var player = CurrentPlayer;
        return player.Melds
            .Where(m => m.Kind == MeldKind.Pon)
            .Select(m => m.Tiles[0].Kind)
            .Where(k => player.Hand.Any(t => t.Kind == k))
            .Distinct()
            .ToList();
    }

    /// <summary>Оголосити закритий Кан: рука лишається закритою, відкривається нова дора, береться кістка з мертвої стіни.</summary>
    public void DeclareClosedKan(TileKind kind)
    {
        if (!ClosedKanOptions().Contains(kind))
        {
            throw new InvalidOperationException($"Закритий Кан {kind} зараз неможливий.");
        }

        var player = CurrentPlayer;
        var tiles = PickTiles(player, kind, 4);
        player.RemoveTiles(tiles);
        player.AddMeld(new Meld(MeldKind.Kan, tiles.OrderBy(t => t).ToList(), IsOpen: false));
        NoteCallMade();
        DrawRinshanFor(player);
    }

    /// <summary>Оголосити Кан з відкритого Пона четвертою кісткою з руки.</summary>
    public void DeclareAddedKan(TileKind kind)
    {
        if (!AddedKanOptions().Contains(kind))
        {
            throw new InvalidOperationException($"Кан з Пона {kind} зараз неможливий.");
        }

        var player = CurrentPlayer;
        var pon = player.Melds.First(m => m.Kind == MeldKind.Pon && m.Tiles[0].Kind == kind);
        var extra = PickTiles(player, kind, 1)[0];
        player.RemoveTiles(new[] { extra });
        var kan = pon with { Kind = MeldKind.Kan, Tiles = pon.Tiles.Append(extra).OrderBy(t => t).ToList() };
        player.ReplaceMeld(pon, kan);
        NoteCallMade();
        DrawRinshanFor(player);
    }

    private void DrawRinshanFor(Player player)
    {
        Wall.RevealNextDora();
        player.Receive(Wall.DrawRinshan(), isDraw: true);
        player.LastDrawWasRinshan = true;
    }

    // ---------- Перемога ----------

    /// <summary>Куітан: «Тільки прості» діє й з відкритою рукою. Встановлюється з налаштувань партії.</summary>
    public bool Kuitan { get; set; } = true;

    internal bool CanRonSeat(int seat)
    {
        if (LastDiscard is null || LastDiscardSeat is not { } from || seat == from)
        {
            return false;
        }

        return !Players[seat].TemporaryFuriten && EvaluateWin(seat, isTsumo: false, LastDiscard.Tile) is not null;
    }

    /// <summary>
    /// Підрахунок перемоги гравця на місці <paramref name="seat"/> (Цумо — кістка вже в руці; Рон — кістка додається до руки).
    /// Повертає null, якщо рука не виграшна або в ній немає яку.
    /// </summary>
    public WinScore? EvaluateWin(int seat, bool isTsumo, Tile winningTile)
    {
        var player = Players[seat];
        var concealed = player.Hand.ToList();
        if (!isTsumo)
        {
            if (player.ConcealedCounts()[winningTile.Kind] >= Tile.CopiesPerKind)
            {
                return null;
            }

            concealed.Add(winningTile);
        }

        var riichi = player.IsRiichi;
        var firstTurn = player.Discards.Count == 0 && !AnyCallMade;
        var context = new WinContext
        {
            ConcealedTiles = concealed,
            Melds = player.Melds,
            WinningTile = winningTile,
            IsTsumo = isTsumo,
            SeatWind = SeatWind(seat),
            RoundWind = RoundWind,
            IsDealer = seat == DealerSeat,
            IsRiichi = riichi && !player.IsDoubleRiichi,
            IsDoubleRiichi = player.IsDoubleRiichi,
            IsIppatsu = riichi && player.IppatsuEligible,
            IsHaitei = isTsumo && Wall.IsExhausted && !player.LastDrawWasRinshan,
            IsHoutei = !isTsumo && Wall.IsExhausted,
            IsRinshan = isTsumo && player.LastDrawWasRinshan,
            IsTenhou = isTsumo && seat == DealerSeat && firstTurn,
            IsChiihou = isTsumo && seat != DealerSeat && firstTurn && !player.LastDrawWasRinshan,
            DoraKinds = Wall.DoraKinds,
            UraDoraKinds = riichi ? Wall.UraDoraKinds : Array.Empty<TileKind>(),
            Kuitan = Kuitan,
        };
        return ScoreCalculator.Evaluate(context);
    }

    /// <summary>Поточний гравець може оголосити Цумо на щойно взятій кістці.</summary>
    public bool CanTsumo() =>
        _dealt && Phase == TurnPhase.Discard && CurrentPlayer.LastDraw is { } drawn &&
        EvaluateWin(CurrentSeat, isTsumo: true, drawn) is not null;

    /// <summary>Оголосити Цумо: раунд завершується, платять усі троє.</summary>
    public WinScore DeclareTsumo()
    {
        RequireDealt();
        RequirePhase(TurnPhase.Discard);

        if (CurrentPlayer.LastDraw is not { } tile ||
            EvaluateWin(CurrentSeat, isTsumo: true, tile) is not { } score)
        {
            throw new InvalidOperationException("Цумо зараз неможливе.");
        }

        EndWithWin(CurrentSeat, fromSeat: null, tile, score);
        return score;
    }

    private int[] ComputePointDeltas(int winner, int? fromSeat, WinScore score)
    {
        var deltas = new int[PlayerCount];
        var dealerWins = winner == DealerSeat;
        if (fromSeat is { } loser)
        {
            var payment = score.RonPayment(dealerWins);
            deltas[loser] -= payment;
            deltas[winner] += payment;
        }
        else
        {
            var (fromDealer, fromOthers) = score.TsumoPayments(dealerWins);
            for (var seat = 0; seat < PlayerCount; seat++)
            {
                if (seat == winner)
                {
                    continue;
                }

                var payment = seat == DealerSeat ? fromDealer : fromOthers;
                deltas[seat] -= payment;
                deltas[winner] += payment;
            }
        }

        // Ставки Риити забирає переможець.
        deltas[winner] += RiichiSticks * RiichiStake;
        return deltas;
    }

    // ---------- Завершення ----------

    /// <summary>Завершує раунд перемогою. <paramref name="fromSeat"/> — хто скинув кістку (Рон); null для Цумо.</summary>
    public void EndWithWin(int winnerSeat, int? fromSeat = null, Tile? winningTile = null, WinScore? score = null)
    {
        CheckSeat(winnerSeat);
        IReadOnlyList<int>? deltas = score is null ? null : ComputePointDeltas(winnerSeat, fromSeat, score);
        End(new RoundResult(RoundOutcome.Win, winnerSeat, fromSeat, winningTile, score, deltas));
    }

    /// <summary>
    /// Нічия: кістки закінчились. Неготові гравці платять готовим (банк 3000): 1 готовий — +3000,
    /// 2 готових — по +1500, 3 готових — по +1000; якщо готових немає або готові всі — очки не змінюються.
    /// Ставки Риити при цьому не повертаються.
    /// </summary>
    public void EndWithExhaustiveDraw() =>
        End(new RoundResult(RoundOutcome.ExhaustiveDraw, PointDeltas: ComputeDrawDeltas()));

    private int[] ComputeDrawDeltas()
    {
        var tenpai = Players
            .Select(p => HandAnalyzer.IsTenpai(p.ConcealedCounts(), p.Melds.Count, p.MeldedCounts()))
            .ToArray();
        var ready = tenpai.Count(t => t);
        var deltas = new int[PlayerCount];
        if (ready is 0 or PlayerCount)
        {
            return deltas;
        }

        var gain = 3000 / ready;
        var loss = 3000 / (PlayerCount - ready);
        for (var seat = 0; seat < PlayerCount; seat++)
        {
            deltas[seat] = tenpai[seat] ? gain : -loss;
        }

        return deltas;
    }

    private void End(RoundResult result)
    {
        if (IsEnded)
        {
            throw new InvalidOperationException("Раунд уже завершено.");
        }

        ClearReactions();
        _pendingRiichiSeat = null;
        Result = result;
        Phase = TurnPhase.Ended;
    }

    private void AdvanceAfterDiscard()
    {
        FinalizePendingRiichi();
        AdvanceTurn();
    }

    private void AdvanceTurn()
    {
        if (Wall.IsExhausted)
        {
            EndWithExhaustiveDraw();
        }
        else
        {
            CurrentSeat = NextSeat(LastDiscardSeat!.Value);
            Phase = TurnPhase.Draw;
        }
    }

    private void ClearReactions()
    {
        _pending.Clear();
        _submitted.Clear();
    }

    /// <summary>Бере з руки <paramref name="count"/> кісток виду; звичайні кістки раніше за червоні п'ятірки.</summary>
    private static List<Tile> PickTiles(Player player, TileKind kind, int count)
    {
        var tiles = player.Hand.Where(t => t.Kind == kind).OrderBy(t => t.IsRed).Take(count).ToList();
        if (tiles.Count != count)
        {
            throw new InvalidOperationException($"У руці гравця {player.Name} немає {count} кісток {kind}.");
        }

        return tiles;
    }

    private void RequireDealt()
    {
        if (!_dealt)
        {
            throw new InvalidOperationException("Спочатку потрібно виконати роздачу.");
        }
    }

    private void RequirePhase(TurnPhase expected)
    {
        if (Phase != expected)
        {
            throw new InvalidOperationException($"Зараз фаза {Phase}, очікувалась {expected}.");
        }
    }

    private static void CheckSeat(int seat)
    {
        if (seat is < 0 or >= PlayerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(seat), seat, "Місце має бути 0..3.");
        }
    }
}
