namespace Ipatsu.Core.Audio;

/// <summary>
/// Дивиться на стан раунду між оновленнями екрана і повідомляє, які звуки треба зіграти
/// (скид, добір людини, Ти/Пон/Кан, Риити, кінець раунду). Не змінює раунд і не залежить від інтерфейсу.
/// </summary>
public sealed class AudioObserver
{
    private readonly int _humanSeat;
    private readonly int[] _discards = new int[Round.PlayerCount];
    private readonly int[] _melds = new int[Round.PlayerCount];
    private readonly int[] _kans = new int[Round.PlayerCount];
    private readonly bool[] _riichi = new bool[Round.PlayerCount];
    private Round? _round;
    private int? _humanDraw;
    private bool _resultSeen;

    public AudioObserver(int humanSeat) => _humanSeat = humanSeat;

    public IReadOnlyList<Sfx> Observe(Round? round)
    {
        var events = new List<Sfx>();
        if (round is null)
        {
            return events;
        }

        if (!ReferenceEquals(round, _round))
        {
            _round = round;
            _resultSeen = false;
            Snapshot(round);
            events.Add(Sfx.RoundStart);
            return events;
        }

        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            var player = round.Players[seat];
            var kans = player.Melds.Count(m => m.Kind == MeldKind.Kan);

            var riichiNow = player.IsRiichi && !_riichi[seat];
            if (riichiNow)
            {
                events.Add(Sfx.Riichi);
            }
            else if (player.Discards.Count > _discards[seat])
            {
                events.Add(Sfx.Discard);
            }

            if (kans > _kans[seat])
            {
                events.Add(Sfx.Kan);
            }
            else if (player.Melds.Count > _melds[seat])
            {
                events.Add(Sfx.Call);
            }

            if (seat == _humanSeat && player.LastDraw?.Id is { } drawId && drawId != _humanDraw)
            {
                events.Add(Sfx.Draw);
            }
        }

        Snapshot(round);

        // Кілька подій за один тік (миттєвий режим ботів): прибираємо дрібні звуки, щоб не було каші.
        if (events.Count > 2)
        {
            events.RemoveAll(e => e is Sfx.Discard or Sfx.Draw);
        }

        if (round.Result is { } result && !_resultSeen)
        {
            _resultSeen = true;
            events.Add(result.Outcome switch
            {
                RoundOutcome.ExhaustiveDraw => Sfx.RoundDraw,
                _ when result.WinnerSeat == _humanSeat => Sfx.Win,
                _ => Sfx.Lose,
            });
        }

        return events;
    }

    private void Snapshot(Round round)
    {
        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            var player = round.Players[seat];
            _discards[seat] = player.Discards.Count;
            _melds[seat] = player.Melds.Count;
            _kans[seat] = player.Melds.Count(m => m.Kind == MeldKind.Kan);
            _riichi[seat] = player.IsRiichi;
        }

        _humanDraw = round.Players[_humanSeat].LastDraw?.Id;
    }
}
