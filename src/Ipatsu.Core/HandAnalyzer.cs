namespace Ipatsu.Core;

/// <summary>
/// Аналіз руки: розбиття на набори, розпізнавання перемоги, очікування (тенпай) і шантен.
/// Усі методи працюють з прихованими кістками руки; злиття враховуються кількістю <c>meldCount</c>
/// (кожне злиття замінює один набір із чотирьох).
/// </summary>
public static class HandAnalyzer
{
    private static readonly int[] OrphanIndexes = TileKind.All()
        .Where(k => k.IsTerminalOrHonor)
        .Select(k => k.Index)
        .ToArray();

    private static int ConcealedCountForWin(int meldCount) => (3 * (4 - meldCount)) + 2;

    // ---------- Розбиття на набори ----------

    /// <summary>
    /// Усі розбиття прихованих кісток на пару та (4 − злиття) наборів.
    /// Повертає порожній список, якщо кількість кісток не відповідає повній руці.
    /// </summary>
    public static IReadOnlyList<HandDecomposition> Decompose(TileCounts counts, int meldCount = 0)
    {
        CheckMeldCount(meldCount);
        var result = new List<HandDecomposition>();
        var c = counts.ToArray();
        if (c.Sum() != ConcealedCountForWin(meldCount))
        {
            return result;
        }

        var sets = new List<HandSet>();
        for (var pair = 0; pair < TileKind.Count; pair++)
        {
            if (c[pair] < 2)
            {
                continue;
            }

            c[pair] -= 2;
            CollectSets(c, 0, sets, TileKind.FromIndex(pair), result);
            c[pair] += 2;
        }

        return result;
    }

    private static void CollectSets(int[] c, int i, List<HandSet> sets, TileKind pair, List<HandDecomposition> result)
    {
        while (i < TileKind.Count && c[i] == 0)
        {
            i++;
        }

        if (i >= TileKind.Count)
        {
            result.Add(new HandDecomposition(pair, sets.ToList()));
            return;
        }

        if (c[i] >= 3)
        {
            c[i] -= 3;
            sets.Add(new HandSet(SetType.Triplet, TileKind.FromIndex(i)));
            CollectSets(c, i, sets, pair, result);
            sets.RemoveAt(sets.Count - 1);
            c[i] += 3;
        }

        if (i < 27 && i % 9 <= 6 && c[i + 1] > 0 && c[i + 2] > 0)
        {
            c[i]--;
            c[i + 1]--;
            c[i + 2]--;
            sets.Add(new HandSet(SetType.Sequence, TileKind.FromIndex(i)));
            CollectSets(c, i, sets, pair, result);
            sets.RemoveAt(sets.Count - 1);
            c[i]++;
            c[i + 1]++;
            c[i + 2]++;
        }
    }

    // ---------- Перемога ----------

    /// <summary>Сім пар: сім різних пар (чотири однакові кістки — не дві пари). Тільки без злиттів.</summary>
    public static bool IsSevenPairs(TileCounts counts, int meldCount = 0)
    {
        if (meldCount != 0 || counts.Total != 14)
        {
            return false;
        }

        var pairs = 0;
        for (var i = 0; i < TileKind.Count; i++)
        {
            if (counts[i] == 2)
            {
                pairs++;
            }
            else if (counts[i] != 0)
            {
                return false;
            }
        }

        return pairs == 7;
    }

    /// <summary>Тринадцять сиріт: усі 13 термінальних та благородних кісток + одна з них вдруге. Тільки без злиттів.</summary>
    public static bool IsThirteenOrphans(TileCounts counts, int meldCount = 0)
    {
        if (meldCount != 0 || counts.Total != 14)
        {
            return false;
        }

        return OrphanIndexes.All(i => counts[i] >= 1) && OrphanIndexes.Sum(i => counts[i]) == 14;
    }

    /// <summary>Усі способи, якими рука з 14 (з урахуванням злиттів) кісток є виграшною.</summary>
    public static IReadOnlyList<WinShape> GetWinShapes(TileCounts counts, int meldCount = 0)
    {
        CheckMeldCount(meldCount);
        var shapes = new List<WinShape>();
        if (Decompose(counts, meldCount).Count > 0)
        {
            shapes.Add(WinShape.Standard);
        }

        if (IsSevenPairs(counts, meldCount))
        {
            shapes.Add(WinShape.SevenPairs);
        }

        if (IsThirteenOrphans(counts, meldCount))
        {
            shapes.Add(WinShape.ThirteenOrphans);
        }

        return shapes;
    }

    public static bool IsComplete(TileCounts counts, int meldCount = 0) => GetWinShapes(counts, meldCount).Count > 0;

    // ---------- Тенпай ----------

    /// <summary>
    /// Кістки, яких не вистачає до перемоги, для руки з 13 (з урахуванням злиттів) кісток.
    /// <paramref name="melded"/> — кістки у злиттях: якщо всі 4 копії вже видно, чекати цю кістку неможливо.
    /// Порожній список — рука не готова (не тенпай).
    /// </summary>
    public static IReadOnlyList<TileKind> GetWaits(TileCounts concealed, int meldCount = 0, TileCounts? melded = null)
    {
        CheckMeldCount(meldCount);
        var waits = new List<TileKind>();
        if (concealed.Total != ConcealedCountForWin(meldCount) - 1)
        {
            return waits;
        }

        foreach (var kind in TileKind.All())
        {
            if (concealed[kind] + (melded?[kind] ?? 0) >= Tile.CopiesPerKind)
            {
                continue;
            }

            var test = concealed.Clone();
            test.Add(kind);
            if (IsComplete(test, meldCount))
            {
                waits.Add(kind);
            }
        }

        return waits;
    }

    public static bool IsTenpai(TileCounts concealed, int meldCount = 0, TileCounts? melded = null) =>
        GetWaits(concealed, meldCount, melded).Count > 0;

    /// <summary>
    /// Для руки з 14 кісток: які скиди дають тенпай і на які кістки (варіанти для Риити та підказок).
    /// </summary>
    public static IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> TenpaiDiscards(
        TileCounts concealed, int meldCount = 0, TileCounts? melded = null)
    {
        CheckMeldCount(meldCount);
        var result = new Dictionary<TileKind, IReadOnlyList<TileKind>>();
        if (concealed.Total != ConcealedCountForWin(meldCount))
        {
            return result;
        }

        foreach (var kind in TileKind.All())
        {
            if (concealed[kind] == 0)
            {
                continue;
            }

            var rest = concealed.Clone();
            rest.Remove(kind);
            var waits = GetWaits(rest, meldCount, melded);
            if (waits.Count > 0)
            {
                result[kind] = waits;
            }
        }

        return result;
    }

    // ---------- Шантен ----------

    /// <summary>
    /// Шантен — скільки кісток не вистачає до тенпай: −1 = рука виграшна, 0 = тенпай (для 13 кісток)
    /// або «один скид до тенпай» (для 14 кісток). Береться мінімум серед стандартної руки, семи пар і тринадцяти сиріт.
    /// </summary>
    public static int Shanten(TileCounts counts, int meldCount = 0)
    {
        CheckMeldCount(meldCount);
        var best = ShantenStandard(counts, meldCount);
        if (meldCount == 0)
        {
            best = Math.Min(best, Math.Min(ShantenSevenPairs(counts), ShantenThirteenOrphans(counts)));
        }

        return best;
    }

    public static int ShantenStandard(TileCounts counts, int meldCount = 0)
    {
        CheckMeldCount(meldCount);
        return new StandardShantenSolver(counts.ToArray(), meldCount).Solve();
    }

    public static int ShantenSevenPairs(TileCounts counts)
    {
        var pairs = 0;
        var kinds = 0;
        for (var i = 0; i < TileKind.Count; i++)
        {
            if (counts[i] >= 1)
            {
                kinds++;
            }

            if (counts[i] >= 2)
            {
                pairs++;
            }
        }

        var shanten = 6 - pairs;
        if (kinds < 7)
        {
            shanten += 7 - kinds;
        }

        return shanten;
    }

    public static int ShantenThirteenOrphans(TileCounts counts)
    {
        var distinct = OrphanIndexes.Count(i => counts[i] >= 1);
        var hasPair = OrphanIndexes.Any(i => counts[i] >= 2);
        return 13 - distinct - (hasPair ? 1 : 0);
    }

    private static void CheckMeldCount(int meldCount)
    {
        if (meldCount is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(meldCount), meldCount, "Кількість злиттів має бути 0..4.");
        }
    }

    /// <summary>Повний перебір розбиття на набори, пари й напівнабори (тааці) для стандартної руки.</summary>
    private sealed class StandardShantenSolver
    {
        private readonly int[] _c;
        private int _mentsu;
        private int _taatsu;
        private bool _pair;
        private int _best = 8;

        public StandardShantenSolver(int[] counts, int meldCount)
        {
            _c = counts;
            _mentsu = meldCount;
        }

        public int Solve()
        {
            Scan(0);
            return _best;
        }

        private void Scan(int i)
        {
            while (i < TileKind.Count && _c[i] == 0)
            {
                i++;
            }

            if (i >= TileKind.Count)
            {
                var taatsu = Math.Max(0, Math.Min(_taatsu, 4 - _mentsu));
                _best = Math.Min(_best, 8 - (2 * _mentsu) - taatsu - (_pair ? 1 : 0));
                return;
            }

            if (_c[i] >= 3)
            {
                _c[i] -= 3;
                _mentsu++;
                Scan(i);
                _mentsu--;
                _c[i] += 3;
            }

            var numbered = i < 27;
            var pos = i % 9;

            if (numbered && pos <= 6 && _c[i + 1] > 0 && _c[i + 2] > 0)
            {
                _c[i]--;
                _c[i + 1]--;
                _c[i + 2]--;
                _mentsu++;
                Scan(i);
                _mentsu--;
                _c[i]++;
                _c[i + 1]++;
                _c[i + 2]++;
            }

            if (_c[i] >= 2)
            {
                _c[i] -= 2;
                if (!_pair)
                {
                    _pair = true;
                    Scan(i);
                    _pair = false;
                }

                _taatsu++;
                Scan(i);
                _taatsu--;
                _c[i] += 2;
            }

            if (numbered && pos <= 7 && _c[i + 1] > 0)
            {
                _c[i]--;
                _c[i + 1]--;
                _taatsu++;
                Scan(i);
                _taatsu--;
                _c[i]++;
                _c[i + 1]++;
            }

            if (numbered && pos <= 6 && _c[i + 2] > 0)
            {
                _c[i]--;
                _c[i + 2]--;
                _taatsu++;
                Scan(i);
                _taatsu--;
                _c[i]++;
                _c[i + 2]++;
            }

            _c[i]--;
            Scan(i);
            _c[i]++;
        }
    }
}
