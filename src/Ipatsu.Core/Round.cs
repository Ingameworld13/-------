namespace Ipatsu.Core;

public enum TurnPhase
{
    /// <summary>Поточний гравець має взяти кістку зі стіни.</summary>
    Draw,

    /// <summary>Поточний гравець має скинути кістку.</summary>
    Discard,

    /// <summary>Раунд завершено.</summary>
    Ended,
}

/// <summary>Один раунд: роздача, черга ходу, добір та скид. Крадіжки й перемоги підключаються окремими розділами.</summary>
public sealed class Round
{
    public const int PlayerCount = 4;
    public const int HandSize = 13;

    private bool _dealt;

    public Round(IReadOnlyList<Player> players, Wall wall, int dealerSeat, TileKind roundWind)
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

    /// <summary>Остання скинута кістка та місце гравця, який її скинув (для реакцій: Ти, Пон, Кан, Рон).</summary>
    public Discard? LastDiscard { get; private set; }

    public int? LastDiscardSeat { get; private set; }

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

    /// <summary>Поточний гравець бере кістку зі стіни.</summary>
    public Tile Draw()
    {
        RequireDealt();
        RequirePhase(TurnPhase.Draw);

        var tile = Wall.DrawLive();
        CurrentPlayer.Receive(tile, isDraw: true);
        Phase = TurnPhase.Discard;
        return tile;
    }

    /// <summary>Поточний гравець скидає кістку. Якщо стіна порожня — нічия, інакше хід переходить далі.</summary>
    public Discard DiscardTile(Tile tile)
    {
        RequireDealt();
        RequirePhase(TurnPhase.Discard);

        var discard = CurrentPlayer.DiscardFromHand(tile);
        LastDiscard = discard;
        LastDiscardSeat = CurrentSeat;

        if (Wall.IsExhausted)
        {
            EndWithExhaustiveDraw();
        }
        else
        {
            CurrentSeat = NextSeat(CurrentSeat);
            Phase = TurnPhase.Draw;
        }

        return discard;
    }

    /// <summary>
    /// Передати хід гравцеві після крадіжки (Ти, Пон, Кан): він не бере кістку, а одразу скидає.
    /// Гравці між ним і попереднім ходом пропускаються.
    /// </summary>
    public void TurnTo(int seat)
    {
        RequireDealt();
        CheckSeat(seat);
        if (IsEnded)
        {
            throw new InvalidOperationException("Раунд уже завершено.");
        }

        CurrentSeat = seat;
        Phase = TurnPhase.Discard;
    }

    public void EndWithWin(int winnerSeat)
    {
        CheckSeat(winnerSeat);
        End(new RoundResult(RoundOutcome.Win, winnerSeat));
    }

    public void EndWithExhaustiveDraw() => End(new RoundResult(RoundOutcome.ExhaustiveDraw));

    private void End(RoundResult result)
    {
        if (IsEnded)
        {
            throw new InvalidOperationException("Раунд уже завершено.");
        }

        Result = result;
        Phase = TurnPhase.Ended;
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
