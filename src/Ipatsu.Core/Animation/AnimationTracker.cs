namespace Ipatsu.Core.Animation;

public enum BannerKind
{
    Riichi,
    Chi,
    Pon,
    Kan,
    Tsumo,
    Ron,
}

/// <summary>Великий напис на столі (Риити, Пон, Рон…) біля місця, що діяло.</summary>
public readonly record struct Banner(BannerKind Kind, int Seat, float Progress);

/// <summary>
/// Відстежує зміни раунду між кадрами й повідомляє, які анімації зараз грають: скид, добір, роздача, злиття, написи.
/// Час передається ззовні (мс), тому логіка не залежить від годинника й легко тестується. Не змінює раунд.
/// </summary>
public sealed class AnimationTracker
{
    public const int DiscardMs = 260;
    public const int DrawMs = 200;
    public const int DealMs = 700;
    public const int MeldMs = 320;
    public const int BannerMs = 1100;

    private const long None = long.MinValue / 2;

    private readonly int _humanSeat;
    private readonly long[] _discardStart = Fill();
    private readonly long[] _drawStart = Fill();
    private readonly long[] _meldStart = Fill();
    private readonly int[] _discards = new int[Round.PlayerCount];
    private readonly int[] _melds = new int[Round.PlayerCount];
    private readonly int[] _kans = new int[Round.PlayerCount];
    private readonly int?[] _draws = new int?[Round.PlayerCount];
    private readonly bool[] _riichi = new bool[Round.PlayerCount];
    private Round? _round;
    private long _dealStart = None;
    private long _bannerStart = None;
    private BannerKind _bannerKind;
    private int _bannerSeat;
    private bool _resultSeen;

    public AnimationTracker(int humanSeat) => _humanSeat = humanSeat;

    /// <summary>Вимкнені анімації: стан відстежується, але всі прогреси завершені.</summary>
    public bool Enabled { get; set; } = true;

    public void Observe(Round? round, long nowMs)
    {
        if (round is null)
        {
            return;
        }

        if (!ReferenceEquals(round, _round))
        {
            _round = round;
            _resultSeen = false;
            ClearTimers();
            Snapshot(round);
            if (Enabled)
            {
                _dealStart = nowMs;
            }

            return;
        }

        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            var player = round.Players[seat];
            var kans = player.Melds.Count(m => m.Kind == MeldKind.Kan);

            if (Enabled)
            {
                if (player.IsRiichi && !_riichi[seat])
                {
                    StartBanner(BannerKind.Riichi, seat, nowMs);
                }

                if (player.Discards.Count > _discards[seat])
                {
                    _discardStart[seat] = nowMs;
                }

                if (kans > _kans[seat])
                {
                    _meldStart[seat] = nowMs;
                    StartBanner(BannerKind.Kan, seat, nowMs);
                }
                else if (player.Melds.Count > _melds[seat])
                {
                    _meldStart[seat] = nowMs;
                    StartBanner(player.Melds[^1].Kind == MeldKind.Chi ? BannerKind.Chi : BannerKind.Pon, seat, nowMs);
                }

                if (player.LastDraw?.Id is { } drawId && drawId != _draws[seat])
                {
                    _drawStart[seat] = nowMs;
                }
            }
        }

        if (round.Result is { } result && !_resultSeen)
        {
            _resultSeen = true;
            if (Enabled && result.Outcome == RoundOutcome.Win && result.WinnerSeat is { } winner)
            {
                StartBanner(result.FromSeat is null ? BannerKind.Tsumo : BannerKind.Ron, winner, nowMs);
            }
        }

        Snapshot(round);
    }

    /// <summary>Прогрес 0..1 слайду останнього скиду місця (1 — анімації немає).</summary>
    public float DiscardProgress(int seat, long nowMs) => Progress(_discardStart[seat], DiscardMs, nowMs);

    /// <summary>Прогрес 0..1 добору кістки місцем.</summary>
    public float DrawProgress(int seat, long nowMs) => Progress(_drawStart[seat], DrawMs, nowMs);

    /// <summary>Прогрес 0..1 роздачі на початку раунду.</summary>
    public float DealProgress(long nowMs) => Progress(_dealStart, DealMs, nowMs);

    /// <summary>Прогрес 0..1 виставлення останнього злиття місця.</summary>
    public float MeldProgress(int seat, long nowMs) => Progress(_meldStart[seat], MeldMs, nowMs);

    public Banner? ActiveBanner(long nowMs)
    {
        var progress = Progress(_bannerStart, BannerMs, nowMs);
        return progress >= 1f ? null : new Banner(_bannerKind, _bannerSeat, progress);
    }

    /// <summary>Чи треба ще перемальовувати кадри для анімацій.</summary>
    public bool IsAnimating(long nowMs)
    {
        if (!Enabled)
        {
            return false;
        }

        if (DealProgress(nowMs) < 1f || ActiveBanner(nowMs) is not null)
        {
            return true;
        }

        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            if (DiscardProgress(seat, nowMs) < 1f || DrawProgress(seat, nowMs) < 1f || MeldProgress(seat, nowMs) < 1f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Плавне уповільнення в кінці (кубічне).</summary>
    public static float EaseOut(float t)
    {
        var u = 1f - Math.Clamp(t, 0f, 1f);
        return 1f - (u * u * u);
    }

    private static long[] Fill()
    {
        var array = new long[Round.PlayerCount];
        Array.Fill(array, None);
        return array;
    }

    private static float Progress(long start, int duration, long now) =>
        start == None || !(now >= start) ? 1f : Math.Clamp((now - start) / (float)duration, 0f, 1f);

    private void StartBanner(BannerKind kind, int seat, long nowMs)
    {
        _bannerKind = kind;
        _bannerSeat = seat;
        _bannerStart = nowMs;
    }

    private void ClearTimers()
    {
        Array.Fill(_discardStart, None);
        Array.Fill(_drawStart, None);
        Array.Fill(_meldStart, None);
        _dealStart = None;
        _bannerStart = None;
    }

    private void Snapshot(Round round)
    {
        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            var player = round.Players[seat];
            _discards[seat] = player.Discards.Count;
            _melds[seat] = player.Melds.Count;
            _kans[seat] = player.Melds.Count(m => m.Kind == MeldKind.Kan);
            _draws[seat] = player.LastDraw?.Id;
            _riichi[seat] = player.IsRiichi;
        }
    }
}
