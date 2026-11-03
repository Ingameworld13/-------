namespace Ipatsu.Core;

/// <summary>
/// Підрахунок виграшної руки: яку, хани, фу, ліміти. Вибирає з усіх можливих розбиттів те, що дає найбільше очок.
/// Повертає null, якщо рука не виграшна або в ній немає жодного яку (дора яку не є).
/// </summary>
public static class ScoreCalculator
{
    private enum GroupType
    {
        Sequence,
        Triplet,
        Quad,
    }

    private enum Wait
    {
        Ryanmen,
        Kanchan,
        Penchan,
        Shanpon,
        Tanki,
    }

    private sealed record Group(GroupType Type, TileKind Kind, bool Open)
    {
        public bool IsSet => Type != GroupType.Sequence;

        public IEnumerable<TileKind> Tiles()
        {
            if (Type == GroupType.Sequence)
            {
                yield return Kind;
                yield return new TileKind(Kind.Suit, Kind.Value + 1);
                yield return new TileKind(Kind.Suit, Kind.Value + 2);
            }
            else
            {
                yield return Kind;
            }
        }
    }

    private sealed record Interpretation(IReadOnlyList<Group> Groups, TileKind Pair, Wait Wait);

    private static readonly HashSet<TileKind> GreenKinds = new()
    {
        TileKind.Parse("2s"), TileKind.Parse("3s"), TileKind.Parse("4s"),
        TileKind.Parse("6s"), TileKind.Parse("8s"), TileKind.Green,
    };

    public static WinScore? Evaluate(WinContext ctx)
    {
        var counts = new TileCounts(ctx.ConcealedTiles.Select(t => t.Kind));
        var meldCount = ctx.Melds.Count;
        var shapes = HandAnalyzer.GetWinShapes(counts, meldCount);
        if (shapes.Count == 0)
        {
            return null;
        }

        var closed = ctx.Melds.All(m => !m.IsOpen);
        var allTiles = ctx.ConcealedTiles.Concat(ctx.Melds.SelectMany(m => m.Tiles)).ToList();
        var dora = CountDora(allTiles, ctx.DoraKinds);
        var ura = ctx.IsRiichi || ctx.IsDoubleRiichi ? CountDora(allTiles, ctx.UraDoraKinds) : 0;
        var red = allTiles.Count(t => t.IsRed);

        WinScore? best = null;

        void Consider(WinScore? candidate)
        {
            if (candidate is not null && (best is null || IsBetter(candidate, best)))
            {
                best = candidate;
            }
        }

        foreach (var shape in shapes)
        {
            switch (shape)
            {
                case WinShape.Standard:
                    foreach (var decomposition in HandAnalyzer.Decompose(counts, meldCount))
                    {
                        foreach (var interpretation in Placements(ctx, decomposition))
                        {
                            Consider(ScoreStandard(ctx, interpretation, closed, counts, dora, ura, red));
                        }
                    }

                    break;
                case WinShape.SevenPairs:
                    Consider(ScoreSevenPairs(ctx, counts, dora, ura, red));
                    break;
                case WinShape.ThirteenOrphans:
                    Consider(ScoreOrphans(ctx));
                    break;
            }
        }

        return best;
    }

    private static bool IsBetter(WinScore a, WinScore b) =>
        (a.BasePoints, a.Han, a.Fu).CompareTo((b.BasePoints, b.Han, b.Fu)) > 0;

    private static int CountDora(IEnumerable<Tile> tiles, IReadOnlyList<TileKind> doraKinds)
    {
        var list = tiles.ToList();
        return doraKinds.Sum(kind => list.Count(t => t.Kind == kind));
    }

    // ---------- Розбиття з урахуванням виграшної кістки ----------

    private static Group MeldGroup(Meld meld) => meld.Kind switch
    {
        MeldKind.Chi => new Group(GroupType.Sequence, meld.Tiles.Select(t => t.Kind).OrderBy(k => k.Index).First(), meld.IsOpen),
        MeldKind.Pon => new Group(GroupType.Triplet, meld.Tiles[0].Kind, meld.IsOpen),
        _ => new Group(GroupType.Quad, meld.Tiles[0].Kind, meld.IsOpen),
    };

    private static IEnumerable<Interpretation> Placements(WinContext ctx, HandDecomposition decomposition)
    {
        var meldGroups = ctx.Melds.Select(MeldGroup).ToList();
        var win = ctx.WinningTile.Kind;
        var setGroups = decomposition.Sets
            .Select(s => new Group(s.Type == SetType.Sequence ? GroupType.Sequence : GroupType.Triplet, s.First, false))
            .ToList();

        IReadOnlyList<Group> Build(int openIndex)
        {
            var list = new List<Group>(meldGroups);
            for (var i = 0; i < setGroups.Count; i++)
            {
                list.Add(i == openIndex ? setGroups[i] with { Open = true } : setGroups[i]);
            }

            return list;
        }

        if (decomposition.Pair == win)
        {
            yield return new Interpretation(Build(-1), decomposition.Pair, Wait.Tanki);
        }

        for (var i = 0; i < setGroups.Count; i++)
        {
            var group = setGroups[i];
            if (group.Type == GroupType.Triplet)
            {
                if (group.Kind == win)
                {
                    // Трійка, добудована чужим скидом, вважається відкритою.
                    yield return new Interpretation(Build(ctx.IsTsumo ? -1 : i), decomposition.Pair, Wait.Shanpon);
                }
            }
            else if (win.IsNumbered && group.Kind.Suit == win.Suit)
            {
                var position = win.Value - group.Kind.Value;
                if (position is < 0 or > 2)
                {
                    continue;
                }

                var wait = position == 1
                    ? Wait.Kanchan
                    : position == 0
                        ? (group.Kind.Value == 7 ? Wait.Penchan : Wait.Ryanmen)
                        : (group.Kind.Value == 1 ? Wait.Penchan : Wait.Ryanmen);
                yield return new Interpretation(Build(-1), decomposition.Pair, wait);
            }
        }
    }

    // ---------- Стандартна рука ----------

    private static WinScore? ScoreStandard(
        WinContext ctx, Interpretation it, bool closed, TileCounts concealed, int dora, int ura, int red)
    {
        var yaku = new List<YakuEntry>();
        var yakuman = 0;
        AddCommon(ctx, closed, yaku, ref yakuman);

        var groups = it.Groups;
        var pair = it.Pair;
        var sets = groups.Where(g => g.IsSet).ToList();
        var sequences = groups.Where(g => !g.IsSet).ToList();
        var kinds = groups.SelectMany(g => g.Tiles()).Append(pair).Distinct().ToList();

        // ----- ятьюмани -----
        var dragonSets = sets.Count(g => g.Kind.Suit == Suit.Dragon);
        var windSets = sets.Count(g => g.Kind.Suit == Suit.Wind);
        if (dragonSets == 3)
        {
            yaku.Add(new YakuEntry(Loc.T("Дайсянген (великі три дракони)"), 13, 1));
            yakuman++;
        }

        if (closed && sets.Count == 4 && sets.All(g => !g.Open))
        {
            yaku.Add(new YakuEntry(Loc.T("Сууанко (чотири закриті трійки)"), 13, 1));
            yakuman++;
        }

        if (sets.Count(g => g.Type == GroupType.Quad) == 4)
        {
            yaku.Add(new YakuEntry(Loc.T("Сууканцу (чотири кани)"), 13, 1));
            yakuman++;
        }

        if (kinds.All(k => k.IsHonor))
        {
            yaku.Add(new YakuEntry(Loc.T("Цуїсо (усі благородні)"), 13, 1));
            yakuman++;
        }

        if (kinds.All(GreenKinds.Contains))
        {
            yaku.Add(new YakuEntry(Loc.T("Рюїсо (усі зелені)"), 13, 1));
            yakuman++;
        }

        if (kinds.All(k => k.IsTerminal))
        {
            yaku.Add(new YakuEntry(Loc.T("Чінроуто (лише термінали)"), 13, 1));
            yakuman++;
        }

        if (windSets == 4)
        {
            yaku.Add(new YakuEntry(Loc.T("Дайсусі (великі чотири вітри)"), 26, 2));
            yakuman += 2;
        }
        else if (windSets == 3 && pair.Suit == Suit.Wind)
        {
            yaku.Add(new YakuEntry(Loc.T("Сьосусі (малі чотири вітри)"), 13, 1));
            yakuman++;
        }

        if (IsNineGates(ctx, closed, concealed))
        {
            yaku.Add(new YakuEntry(Loc.T("Чурен пото (дев'ять брам)"), 13, 1));
            yakuman++;
        }

        if (yakuman > 0)
        {
            return MakeYakuman(WinShape.Standard, yaku, yakuman);
        }

        // ----- звичайні яку -----
        var yakuhaiPair = pair.Suit == Suit.Dragon || pair == ctx.RoundWind || pair == ctx.SeatWind;
        var isPinfu = closed && groups.All(g => !g.IsSet) && it.Wait == Wait.Ryanmen && !yakuhaiPair;
        if (isPinfu)
        {
            yaku.Add(new YakuEntry(Loc.T("Пінфу"), 1));
        }

        if (closed)
        {
            var identicalPairs = sequences
                .GroupBy(g => g.Kind)
                .Sum(group => group.Count() / 2);
            if (identicalPairs >= 2)
            {
                yaku.Add(new YakuEntry(Loc.T("Рянпейко (дві пари однакових послідовностей)"), 3));
            }
            else if (identicalPairs == 1)
            {
                yaku.Add(new YakuEntry(Loc.T("Іпейко (дві однакові послідовності)"), 1));
            }
        }

        foreach (var set in sets)
        {
            if (set.Kind.Suit == Suit.Dragon)
            {
                yaku.Add(new YakuEntry(Loc.T("Трійка драконів: {0}", set.Kind.DisplayName), 1));
            }
            else if (set.Kind.Suit == Suit.Wind)
            {
                if (set.Kind == ctx.RoundWind)
                {
                    yaku.Add(new YakuEntry(Loc.T("Вітер раунду: {0}", set.Kind.DisplayName), 1));
                }

                if (set.Kind == ctx.SeatWind)
                {
                    yaku.Add(new YakuEntry(Loc.T("Вітер гравця: {0}", set.Kind.DisplayName), 1));
                }
            }
        }

        if (kinds.All(k => k.IsSimple) && (closed || ctx.Kuitan))
        {
            yaku.Add(new YakuEntry(Loc.T("Тільки прості"), 1));
        }

        if (sets.Count == 4)
        {
            yaku.Add(new YakuEntry(Loc.T("Тойтой (лише трійки)"), 2));
        }

        if (sets.Count(g => !g.Open) >= 3)
        {
            yaku.Add(new YakuEntry(Loc.T("Саннанко (три закриті трійки)"), 2));
        }

        if (sets.Count(g => g.Type == GroupType.Quad) == 3)
        {
            yaku.Add(new YakuEntry(Loc.T("Санканцу (три кани)"), 2));
        }

        if (Enumerable.Range(1, 9).Any(v => sets.Count(g => g.Kind.IsNumbered && g.Kind.Value == v) == 3 &&
                                             sets.Where(g => g.Kind.IsNumbered && g.Kind.Value == v)
                                                 .Select(g => g.Kind.Suit).Distinct().Count() == 3))
        {
            yaku.Add(new YakuEntry(Loc.T("Саншоку докоу (однакові трійки в трьох мастях)"), 2));
        }

        if (Enumerable.Range(1, 7).Any(v => sequences.Where(g => g.Kind.Value == v)
                                                  .Select(g => g.Kind.Suit).Distinct().Count() == 3))
        {
            yaku.Add(new YakuEntry(Loc.T("Саншоку дзюнь (однакові послідовності в трьох мастях)"), closed ? 2 : 1));
        }

        foreach (var suit in new[] { Suit.Pin, Suit.Sou, Suit.Man })
        {
            var values = sequences.Where(g => g.Kind.Suit == suit).Select(g => g.Kind.Value).ToHashSet();
            if (values.Contains(1) && values.Contains(4) && values.Contains(7))
            {
                yaku.Add(new YakuEntry(Loc.T("Ітцу (повний стрейт 1–9)"), closed ? 2 : 1));
                break;
            }
        }

        AddTerminalYaku(groups, pair, closed, yaku);

        if (dragonSets == 2 && pair.Suit == Suit.Dragon)
        {
            yaku.Add(new YakuEntry(Loc.T("Сьосянген (малі три дракони)"), 2));
        }

        AddSuitYaku(kinds, closed, yaku);

        var yakuHan = yaku.Sum(y => y.Han);
        if (yakuHan == 0)
        {
            return null;
        }

        var fu = ComputeFu(ctx, it, closed, isPinfu);
        return Make(WinShape.Standard, yaku, yakuHan, fu, dora, ura, red);
    }

    private static void AddTerminalYaku(IReadOnlyList<Group> groups, TileKind pair, bool closed, List<YakuEntry> yaku)
    {
        bool HasTerminalOrHonor(Group g) => g.Tiles().Any(k => k.IsTerminalOrHonor);

        if (!groups.All(HasTerminalOrHonor) || !pair.IsTerminalOrHonor)
        {
            return;
        }

        var hasSequence = groups.Any(g => !g.IsSet);
        var hasHonor = groups.Any(g => g.Kind.IsHonor) || pair.IsHonor;
        if (!hasSequence)
        {
            yaku.Add(new YakuEntry(Loc.T("Хонроуто (лише термінали й благородні)"), 2));
        }
        else if (hasHonor)
        {
            yaku.Add(new YakuEntry(Loc.T("Чанта (термінал чи благородна в кожному наборі)"), closed ? 2 : 1));
        }
        else
        {
            yaku.Add(new YakuEntry(Loc.T("Джунчан (термінал у кожному наборі)"), closed ? 3 : 2));
        }
    }

    private static void AddSuitYaku(IEnumerable<TileKind> kinds, bool closed, List<YakuEntry> yaku)
    {
        var list = kinds.ToList();
        var suits = list.Where(k => k.IsNumbered).Select(k => k.Suit).Distinct().ToList();
        if (suits.Count != 1)
        {
            return;
        }

        if (list.Any(k => k.IsHonor))
        {
            yaku.Add(new YakuEntry(Loc.T("Хоніцу (одна масть і благородні)"), closed ? 3 : 2));
        }
        else
        {
            yaku.Add(new YakuEntry(Loc.T("Чиніцу (одна масть)"), closed ? 6 : 5));
        }
    }

    private static bool IsNineGates(WinContext ctx, bool closed, TileCounts concealed)
    {
        if (!closed || ctx.Melds.Count > 0)
        {
            return false;
        }

        foreach (var suit in new[] { Suit.Pin, Suit.Sou, Suit.Man })
        {
            var counts = Enumerable.Range(1, 9).Select(v => concealed[new TileKind(suit, v)]).ToArray();
            if (counts.Sum() == 14 && counts[0] >= 3 && counts[8] >= 3 && counts.Skip(1).Take(7).All(c => c >= 1))
            {
                return true;
            }
        }

        return false;
    }

    private static int ComputeFu(WinContext ctx, Interpretation it, bool closed, bool isPinfu)
    {
        if (isPinfu)
        {
            return ctx.IsTsumo ? 20 : 30;
        }

        var fu = 20;
        if (closed && !ctx.IsTsumo)
        {
            fu += 10;
        }

        if (ctx.IsTsumo)
        {
            fu += 2;
        }

        foreach (var set in it.Groups.Where(g => g.IsSet))
        {
            var setFu = set.Kind.IsTerminalOrHonor ? 4 : 2;
            if (!set.Open)
            {
                setFu *= 2;
            }

            if (set.Type == GroupType.Quad)
            {
                setFu *= 4;
            }

            fu += setFu;
        }

        if (it.Pair.Suit == Suit.Dragon)
        {
            fu += 2;
        }

        if (it.Pair == ctx.RoundWind)
        {
            fu += 2;
        }

        if (it.Pair == ctx.SeatWind)
        {
            fu += 2;
        }

        if (it.Wait is Wait.Kanchan or Wait.Penchan or Wait.Tanki)
        {
            fu += 2;
        }

        if (!closed && fu == 20)
        {
            return 30;
        }

        return (fu + 9) / 10 * 10;
    }

    // ---------- Сім пар та тринадцять сиріт ----------

    private static WinScore? ScoreSevenPairs(WinContext ctx, TileCounts counts, int dora, int ura, int red)
    {
        var yaku = new List<YakuEntry>();
        var yakuman = 0;
        AddCommon(ctx, closed: true, yaku, ref yakuman);

        var kinds = counts.Kinds().Distinct().ToList();
        if (kinds.All(k => k.IsHonor))
        {
            yaku.Add(new YakuEntry(Loc.T("Цуїсо (усі благородні)"), 13, 1));
            yakuman++;
        }

        if (yakuman > 0)
        {
            return MakeYakuman(WinShape.SevenPairs, yaku, yakuman);
        }

        yaku.Add(new YakuEntry(Loc.T("Сім пар"), 2));
        if (kinds.All(k => k.IsSimple))
        {
            yaku.Add(new YakuEntry(Loc.T("Тільки прості"), 1));
        }

        if (kinds.All(k => k.IsTerminalOrHonor))
        {
            yaku.Add(new YakuEntry(Loc.T("Хонроуто (лише термінали й благородні)"), 2));
        }

        AddSuitYaku(kinds, closed: true, yaku);
        return Make(WinShape.SevenPairs, yaku, yaku.Sum(y => y.Han), 25, dora, ura, red);
    }

    private static WinScore? ScoreOrphans(WinContext ctx)
    {
        var yaku = new List<YakuEntry>();
        var yakuman = 0;
        AddCommon(ctx, closed: true, yaku, ref yakuman);
        yaku.RemoveAll(y => !y.IsYakuman);
        yaku.Add(new YakuEntry(Loc.T("Тринадцять сиріт"), 13, 1));
        return MakeYakuman(WinShape.ThirteenOrphans, yaku, yakuman + 1);
    }

    // ---------- Спільні яку ----------

    private static void AddCommon(WinContext ctx, bool closed, List<YakuEntry> yaku, ref int yakuman)
    {
        if (ctx.IsTenhou)
        {
            yaku.Add(new YakuEntry(Loc.T("Тенхо (небесна перемога)"), 13, 1));
            yakuman++;
        }

        if (ctx.IsChiihou)
        {
            yaku.Add(new YakuEntry(Loc.T("Чіхо (земна перемога)"), 13, 1));
            yakuman++;
        }

        if (ctx.IsDoubleRiichi)
        {
            yaku.Add(new YakuEntry(Loc.T("Дабл-риити"), 2));
        }
        else if (ctx.IsRiichi)
        {
            yaku.Add(new YakuEntry(Loc.T("Риити"), 1));
        }

        if ((ctx.IsRiichi || ctx.IsDoubleRiichi) && ctx.IsIppatsu)
        {
            yaku.Add(new YakuEntry(Loc.T("Іпацу"), 1));
        }

        if (closed && ctx.IsTsumo)
        {
            yaku.Add(new YakuEntry(Loc.T("Мен-цумо"), 1));
        }

        if (ctx.IsHaitei)
        {
            yaku.Add(new YakuEntry(Loc.T("Хайтей (цумо на останній кістці)"), 1));
        }

        if (ctx.IsHoutei)
        {
            yaku.Add(new YakuEntry(Loc.T("Хоутей (Рон на останньому скиді)"), 1));
        }

        if (ctx.IsRinshan)
        {
            yaku.Add(new YakuEntry(Loc.T("Ринсян (цумо після Кану)"), 1));
        }
    }

    // ---------- Очки ----------

    private static WinScore MakeYakuman(WinShape shape, List<YakuEntry> yaku, int yakumanCount)
    {
        var onlyYakuman = yaku.Where(y => y.IsYakuman).ToList();
        return new WinScore(shape, onlyYakuman, 0, 0, 0, 13 * yakumanCount, 0, yakumanCount, LimitKind.Yakuman, 8000 * yakumanCount);
    }

    private static WinScore Make(WinShape shape, List<YakuEntry> yaku, int yakuHan, int fu, int dora, int ura, int red)
    {
        var han = yakuHan + dora + ura + red;
        var (basePoints, limit) = BaseAndLimit(han, fu);
        return new WinScore(shape, yaku, dora, ura, red, han, fu, 0, limit, basePoints);
    }

    private static (int Base, LimitKind Limit) BaseAndLimit(int han, int fu)
    {
        if (han >= 13)
        {
            return (8000, LimitKind.KazoeYakuman);
        }

        if (han >= 11)
        {
            return (6000, LimitKind.Sanbaiman);
        }

        if (han >= 8)
        {
            return (4000, LimitKind.Baiman);
        }

        if (han >= 6)
        {
            return (3000, LimitKind.Haneman);
        }

        if (han >= 5)
        {
            return (2000, LimitKind.Mangan);
        }

        var basePoints = fu * (1 << (han + 2));
        return basePoints >= 2000 ? (2000, LimitKind.Mangan) : (basePoints, LimitKind.None);
    }
}
