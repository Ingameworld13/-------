namespace Ipatsu.Core;

///  хід партії
public sealed class GameController
{
    public static readonly TimeSpan RonTimeLimit = TimeSpan.FromSeconds(3);

    private readonly Match _match;
    private readonly IBot?[] _bots = new IBot?[Round.PlayerCount];
    private bool _reactionsPrepared;

    public GameController(Match match, Func<int, IBot>? botFactory = null, bool autoplayHuman = false)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        botFactory ??= _ => new ShantenBot();
        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            if (autoplayHuman || !match.Players[seat].IsHuman)
            {
                _bots[seat] = botFactory(seat);
            }
        }
    }

    public Match Match => _match;
    public Round? Round => _match.CurrentRound;
    public ControllerState State { get; private set; } = ControllerState.NotStarted;

    /// Таймер Рон
    public TimeSpan? RonTimeLeft { get; private set; }
    public int HumanSeat => _match.Settings.HumanSeat;
    public event Action<GameEvent>? EventRaised;

    /// Початок раунду
    public void StartNextRound()
    {
        if (State is not (ControllerState.NotStarted or ControllerState.RoundEnded))
        {
            throw new InvalidOperationException($"Новий раунд зараз почати не можна (стан {State}).");
        }
        var round = _match.StartRound();
        _reactionsPrepared = false;
        RonTimeLeft = null;
        State = ControllerState.Running;
        Raise(new GameEvent(GameEventType.RoundStarted, round.DealerSeat));
    }

    /// Виконання дії гравця
    public ControllerState Step()
    {
        if (State != ControllerState.Running)
        {
            return State;
        }

        var round = _match.CurrentRound!;
        switch (round.Phase)
        {
            case TurnPhase.Draw:
                var seat = round.CurrentSeat;
                Raise(new GameEvent(GameEventType.Drew, seat, round.Draw()));
                break;
            case TurnPhase.Discard:
                StepDiscardPhase(round);
                break;
            case TurnPhase.Reaction:
                StepReactionPhase(round);
                break;
        }

        Settle(round);
        return State;
    }

    /// Виконання дії ботів
    public ControllerState Advance()
    {
        var guard = 0;
        while (State == ControllerState.Running)
        {
            if (++guard > 10_000)
            {
                throw new InvalidOperationException("Контролер не зупиняється: можливий нескінченний цикл.");
            }

            Step();
        }

        return State;
    }

    /// Ліміт на Рон
    public ControllerState Tick(TimeSpan elapsed)
    {
        if (State == ControllerState.WaitingForHumanReaction && RonTimeLeft is { } left)
        {
            left -= elapsed;
            if (left <= TimeSpan.Zero)
            {
                HumanReact(Reaction.Pass);
            }
            else
            {
                RonTimeLeft = left;
            }
        }

        return State;
    }

    // Дії людини

    public void HumanDiscard(Tile tile) => HumanTurn(round => Discard(round, tile, riichi: false));

    public void HumanRiichi(Tile tile) => HumanTurn(round => Discard(round, tile, riichi: true));

    public void HumanTsumo() => HumanTurn(round => round.DeclareTsumo());

    public void HumanClosedKan(TileKind kind) => HumanTurn(round =>
    {
        round.DeclareClosedKan(kind);
        Raise(new GameEvent(GameEventType.ClosedKan, round.CurrentSeat, Meld: round.CurrentPlayer.Melds.Last()));
    });

    public void HumanAddedKan(TileKind kind) => HumanTurn(round =>
    {
        round.DeclareAddedKan(kind);
        var meld = round.CurrentPlayer.Melds.First(m => m.Kind == MeldKind.Kan && m.Tiles[0].Kind == kind);
        Raise(new GameEvent(GameEventType.AddedKan, round.CurrentSeat, Meld: meld));
    });

    public void HumanReact(Reaction reaction)
    {
        if (State != ControllerState.WaitingForHumanReaction)
        {
            throw new InvalidOperationException($"Людина зараз не відповідає на скид (стан {State}).");
        }

        var round = _match.CurrentRound!;
        RonTimeLeft = null;
        State = ControllerState.Running;
        Submit(round, HumanSeat, reaction);
        Settle(round);
    }

    private void HumanTurn(Action<Round> action)
    {
        if (State != ControllerState.WaitingForHumanTurn)
        {
            throw new InvalidOperationException($"Зараз не хід людини (стан {State}).");
        }

        var round = _match.CurrentRound!;
        State = ControllerState.Running;
        action(round);
        Settle(round);
    }

    // Внутрішня логіка

    private void StepDiscardPhase(Round round)
    {
        var seat = round.CurrentSeat;
        if (_bots[seat] is not { } bot)
        {
            // Людина в Риити: якщо ні Цумо, ні Кану, скидаємо щойно взяту кістку автоматично
            if (round.MustDiscardDrawnTile && !round.CanTsumo() && round.ClosedKanOptions().Count == 0)
            {
                Discard(round, round.CurrentPlayer.LastDraw!.Value, riichi: false);
                return;
            }

            State = ControllerState.WaitingForHumanTurn;
            return;
        }

        if (round.CanTsumo() && bot.ShouldTsumo(round, seat))
        {
            round.DeclareTsumo();
            return;
        }

        if (bot.ChooseKan(round, seat) is { } kan)
        {
            if (round.ClosedKanOptions().Contains(kan))
            {
                round.DeclareClosedKan(kan);
                Raise(new GameEvent(GameEventType.ClosedKan, seat, Meld: round.Players[seat].Melds.Last()));
                return;
            }

            if (round.AddedKanOptions().Contains(kan))
            {
                round.DeclareAddedKan(kan);
                var meld = round.Players[seat].Melds.First(m => m.Kind == MeldKind.Kan && m.Tiles[0].Kind == kan);
                Raise(new GameEvent(GameEventType.AddedKan, seat, Meld: meld));
                return;
            }
        }

        if (bot.ChooseRiichi(round, seat) is { } riichiTile && round.RiichiOptions().ContainsKey(riichiTile.Kind))
        {
            Discard(round, riichiTile, riichi: true);
            return;
        }

        Discard(round, bot.ChooseDiscard(round, seat), riichi: false);
    }

    private void Discard(Round round, Tile tile, bool riichi)
    {
        var seat = round.CurrentSeat;
        if (riichi)
        {
            round.DeclareRiichi(tile);
        }
        else
        {
            round.DiscardTile(tile);
        }

        Raise(new GameEvent(GameEventType.Discarded, seat, tile, Riichi: riichi));
    }

    private void StepReactionPhase(Round round)
    {
        if (!_reactionsPrepared)
        {
            _reactionsPrepared = true;
            var botTakesRon = false;
            foreach (var seat in round.PendingReactions.Keys.ToList())
            {
                if (round.Phase != TurnPhase.Reaction)
                {
                    break;
                }

                if (_bots[seat] is not { } bot)
                {
                    continue;
                }

                var reaction = bot.ChooseReaction(round, seat);
                if (!round.GetReactionOptions(seat).Allows(reaction))
                {
                    reaction = Reaction.Pass;
                }

                botTakesRon |= reaction.Type == ReactionType.Ron;
                Submit(round, seat, reaction);
            }

            if (round.Phase != TurnPhase.Reaction)
            {
                return;
            }

            // Сюди доходимо, лише якщо залишилась невідповідь людини.
            RonTimeLeft = botTakesRon && round.GetReactionOptions(HumanSeat).CanRon ? RonTimeLimit : null;
        }

        State = ControllerState.WaitingForHumanReaction;
    }

    private void Submit(Round round, int seat, Reaction reaction)
    {
        var meldsBefore = round.Players.Select(p => p.Melds.Count).ToArray();
        round.SubmitReaction(seat, reaction);
        if (round.Phase == TurnPhase.Reaction || round.IsEnded)
        {
            return;
        }

        for (var s = 0; s < Round.PlayerCount; s++)
        {
            if (round.Players[s].Melds.Count > meldsBefore[s])
            {
                Raise(new GameEvent(GameEventType.Called, s, Meld: round.Players[s].Melds.Last()));
            }
        }
    }

    private void Settle(Round round)
    {
        if (round.Phase != TurnPhase.Reaction)
        {
            _reactionsPrepared = false;
            RonTimeLeft = null;
        }

        if (!round.IsEnded)
        {
            return;
        }

        var result = round.Result!;
        _match.FinishRound();
        Raise(new GameEvent(GameEventType.RoundEnded, result.WinnerSeat ?? -1, Result: result));
        if (_match.IsOver)
        {
            State = ControllerState.MatchEnded;
            Raise(new GameEvent(GameEventType.MatchEnded, -1));
        }
        else
        {
            State = ControllerState.RoundEnded;
        }
    }

    private void Raise(GameEvent gameEvent) => EventRaised?.Invoke(gameEvent);
}
