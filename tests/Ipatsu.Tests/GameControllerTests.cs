using Ipatsu.Core;

namespace Ipatsu.Tests;

public class GameControllerTests
{
    private const string Tenpai13 = "123456789m 123p 5s"; // чекає на 5s (танкі), яку: ітцу
    private const string Junk = "1s 4s 7s 2p 5p 8p E S W N Wh Rd Gr";

    /// <summary>Бот, що скидає першу «5s» з руки (для сценарію конфлікту Рон).</summary>
    private sealed class DiscardFiveBot : IBot
    {
        public bool ShouldTsumo(Round round, int seat) => true;

        public Tile ChooseDiscard(Round round, int seat) =>
            round.Players[seat].Hand.First(t => t.Kind == TileKind.Parse("5s"));

        public Reaction ChooseReaction(Round round, int seat) => Reaction.Pass;
    }

    private static GameController Create(int seed, GameMode mode = GameMode.Tonsen, bool autoplay = false, bool fastBots = true)
    {
        var match = new Match(new GameSettings { Seed = seed, Mode = mode });
        return new GameController(
            match,
            seat => fastBots ? new RandomBot(new Random(seed * 7 + seat)) : new ShantenBot(new Random(seed * 7 + seat)),
            autoplay);
    }

    /// <summary>Політика людини: Цумо/Рон беремо, інакше скидаємо першу кістку й пасуємо.</summary>
    private static ControllerState HumanStep(GameController c, ControllerState state)
    {
        var round = c.Round!;
        if (state == ControllerState.WaitingForHumanTurn)
        {
            if (round.CanTsumo())
            {
                c.HumanTsumo();
            }
            else
            {
                c.HumanDiscard(round.MustDiscardDrawnTile ? round.CurrentPlayer.LastDraw!.Value : round.CurrentPlayer.Hand[0]);
            }
        }
        else
        {
            c.HumanReact(round.GetReactionOptions(c.HumanSeat).CanRon ? Reaction.Ron : Reaction.Pass);
        }

        return c.Advance();
    }

    private static void PlayRoundAsHuman(GameController c)
    {
        var state = c.Advance();
        for (var i = 0; i < 5000; i++)
        {
            if (state is ControllerState.RoundEnded or ControllerState.MatchEnded)
            {
                return;
            }

            state = HumanStep(c, state);
        }

        Assert.Fail("Раунд не завершується.");
    }

    private static void PlayWholeMatch(GameController c, out int started, out int ended, out int matchEnded, int maxRounds = 500)
    {
        int s = 0, e = 0, m = 0;
        c.EventRaised += ev =>
        {
            s += ev.Type == GameEventType.RoundStarted ? 1 : 0;
            e += ev.Type == GameEventType.RoundEnded ? 1 : 0;
            m += ev.Type == GameEventType.MatchEnded ? 1 : 0;
        };

        c.StartNextRound();
        var rounds = 1;
        while (c.Advance() == ControllerState.RoundEnded && rounds++ < maxRounds)
        {
            c.StartNextRound();
        }

        started = s;
        ended = e;
        matchEnded = m;
    }

    [Fact]
    public void Autoplay_PlaysRoundsInARow_EveryStartedRoundEnds()
    {
        for (var seed = 1; seed <= 15; seed++)
        {
            var c = Create(seed, autoplay: true);
            PlayWholeMatch(c, out var started, out var ended, out _, maxRounds: 6);

            Assert.True(c.State is ControllerState.RoundEnded or ControllerState.MatchEnded);
            Assert.Equal(started, ended);
        }
    }

    [Fact]
    public void Autoplay_WithShantenBots_MatchEndsWhenSomeoneRunsOutOfPoints()
    {
        var match = new Match(new GameSettings { Seed = 3, StartingPoints = 1000 });
        var c = new GameController(match, seat => new ShantenBot(new Random(seat)), autoplayHuman: true);
        PlayWholeMatch(c, out var started, out var ended, out var matchEnded, maxRounds: 100);

        Assert.Equal(ControllerState.MatchEnded, c.State);
        Assert.Equal(MatchEndReason.PlayerOutOfPoints, match.EndReason);
        Assert.Equal(started, ended);
        Assert.Equal(1, matchEnded);
        Assert.Throws<InvalidOperationException>(() => c.StartNextRound());
    }

    [Fact]
    public void Human_IsAskedForTurnAndReactions_AndRoundsFinish()
    {
        for (var seed = 1; seed <= 30; seed++)
        {
            var c = Create(seed);
            c.StartNextRound();
            PlayRoundAsHuman(c);
            Assert.NotNull(c.Round!.Result);
        }
    }

    [Fact]
    public void Step_StopsForHuman_WhoIsTheDealer()
    {
        var c = Create(5);
        var events = new List<GameEvent>();
        c.EventRaised += events.Add;
        c.StartNextRound();
        Assert.Equal(ControllerState.Running, c.State);
        Assert.Single(events);
        Assert.Equal(GameEventType.RoundStarted, events[0].Type);

        // Дилер (людина, місце 0) вже має 14 кісток: перший же крок чекає на його скид.
        Assert.Equal(c.HumanSeat, c.Match.DealerSeat);
        Assert.Equal(ControllerState.WaitingForHumanTurn, c.Step());

        // Після скиду людини боти ходять по одному кроку: добір, потім скид.
        c.HumanDiscard(c.Round!.CurrentPlayer.Hand[0]);
        Assert.Equal(GameEventType.Discarded, events[^1].Type);
        var before = events.Count;
        Assert.Equal(ControllerState.Running, c.Step());
        Assert.Equal(before + 1, events.Count);
        Assert.Equal(GameEventType.Drew, events[^1].Type);
    }

    [Fact]
    public void HumanActions_AreRejected_WhenNotWaiting()
    {
        var c = Create(2);
        c.StartNextRound();
        Assert.Throws<InvalidOperationException>(() => c.HumanReact(Reaction.Pass));
        Assert.Throws<InvalidOperationException>(() => c.HumanDiscard(c.Round!.Players[0].Hand[0]));
        Assert.Throws<InvalidOperationException>(() => c.StartNextRound());
    }

    [Fact]
    public void RoundEnd_AppliesPointDeltas_AndNextRoundCanStart()
    {
        var c = Create(11);
        c.StartNextRound();
        PlayRoundAsHuman(c);
        var round = c.Round!;
        var deltas = round.Result!.PointDeltas!;

        // Очки гравців = старт + зміни + (мінус ставки Риити, що вже списані в раунді, і ще не повернулись).
        var riichiPaid = round.Players.Count(p => p.IsRiichi) * Round.RiichiStake;
        Assert.Equal(25000 * 4 + deltas.Sum() - riichiPaid, c.Match.Players.Sum(p => p.Points));
        if (c.State == ControllerState.RoundEnded)
        {
            c.StartNextRound();
            Assert.Equal(ControllerState.Running, c.State);
        }
    }

    /// <summary>
    /// Готує сцену: місце 3 скидає 5s, на неї чекають і людина (місце 0), і бот (місце 1).
    /// Контролер зупиняється, чекаючи відповіді людини з таймером Рон.
    /// </summary>
    private static GameController CreateRonConflict()
    {
        var match = new Match(new GameSettings { Seed = 1 });
        var c = new GameController(match, seat => seat == 3 ? new DiscardFiveBot() : new RandomBot(new Random(seat)));
        c.StartNextRound();

        foreach (var p in match.Players)
        {
            p.ResetForRound();
        }

        string[] hands = { Tenpai13, Tenpai13, Junk, "5s " + Junk };
        var copies = new int[TileKind.Count];
        for (var seat = 0; seat < 4; seat++)
        {
            foreach (var kind in TileKind.ParseMany(hands[seat]))
            {
                match.Players[seat].Receive(new Tile(kind, copies[kind.Index]++), isDraw: false);
            }
        }

        var round = new Round(match.Players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        round.StartFromPreparedHands(3, TurnPhase.Discard);
        typeof(Match).GetProperty(nameof(Match.CurrentRound))!.SetValue(match, round);

        Assert.Equal(ControllerState.WaitingForHumanReaction, c.Advance());
        return c;
    }

    [Fact]
    public void RonConflict_HumanGetsThreeSeconds_ThenBotWinsOnTimeout()
    {
        var c = CreateRonConflict();
        Assert.Equal(GameController.RonTimeLimit, c.RonTimeLeft);
        Assert.True(c.Round!.GetReactionOptions(c.HumanSeat).CanRon);

        Assert.Equal(ControllerState.WaitingForHumanReaction, c.Tick(TimeSpan.FromSeconds(1)));
        Assert.Equal(TimeSpan.FromSeconds(2), c.RonTimeLeft);

        var after = c.Tick(TimeSpan.FromSeconds(2.5));
        Assert.True(after is ControllerState.RoundEnded or ControllerState.MatchEnded);
        var result = c.Round!.Result!;
        Assert.Equal(RoundOutcome.Win, result.Outcome);
        Assert.Equal(1, result.WinnerSeat);
        Assert.Equal(3, result.FromSeat);
        Assert.Null(c.RonTimeLeft);
    }

    [Fact]
    public void RonConflict_HumanWins_IfHeDeclaresInTime()
    {
        var c = CreateRonConflict();
        c.Tick(TimeSpan.FromSeconds(1));
        c.HumanReact(Reaction.Ron);

        Assert.True(c.State is ControllerState.RoundEnded or ControllerState.MatchEnded);
        Assert.Equal(c.HumanSeat, c.Round!.Result!.WinnerSeat);
        Assert.Null(c.RonTimeLeft);
    }

    [Fact]
    public void NoRonConflict_MeansNoTimer()
    {
        // Людина може лише пасувати/красти, а Рон нікому не доступний: таймера немає.
        for (var seed = 1; seed <= 40; seed++)
        {
            var c = Create(seed);
            c.StartNextRound();
            var state = c.Advance();
            for (var i = 0; i < 5000 && state is ControllerState.WaitingForHumanTurn or ControllerState.WaitingForHumanReaction; i++)
            {
                if (state == ControllerState.WaitingForHumanReaction && !c.Round!.GetReactionOptions(c.HumanSeat).CanRon)
                {
                    Assert.Null(c.RonTimeLeft);
                }

                state = HumanStep(c, state);
            }
        }
    }
}
