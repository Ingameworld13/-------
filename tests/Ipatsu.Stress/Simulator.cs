using Ipatsu.Core;

namespace Ipatsu.Stress;

/// <summary>Порушення інваріанта гри (помилка в логіці, а не в тесті).</summary>
public sealed class InvariantViolation : Exception
{
    public InvariantViolation(string message)
        : base(message)
    {
    }
}

public sealed record SimulationOptions
{
    public int Matches { get; init; } = 1000;

    public int FirstSeed { get; init; } = 1;

    public int Threads { get; init; } = Environment.ProcessorCount;

    /// <summary>Перевіряти інваріанти кожні N кроків (1 = після кожного кроку).</summary>
    public int CheckEvery { get; init; } = 1;

    public int MaxRoundsPerMatch { get; init; } = 500;

    public int MaxStepsPerRound { get; init; } = 5000;

    public static SimulationOptions Parse(string[] args)
    {
        var options = new SimulationOptions();
        for (var i = 0; i + 1 < args.Length; i += 2)
        {
            var value = int.Parse(args[i + 1]);
            options = args[i] switch
            {
                "--matches" => options with { Matches = value },
                "--seed" => options with { FirstSeed = value },
                "--threads" => options with { Threads = Math.Max(1, value) },
                "--check-every" => options with { CheckEvery = Math.Max(1, value) },
                "--max-rounds" => options with { MaxRoundsPerMatch = value },
                _ => throw new ArgumentException($"Невідомий параметр {args[i]}. Доступні: --matches --seed --threads --check-every --max-rounds"),
            };
        }

        return options;
    }
}

public static class Simulator
{
    /// <summary>Грає <see cref="SimulationOptions.Matches"/> повних партій ботів і збирає статистику та помилки.</summary>
    public static SimulationReport Run(SimulationOptions options, Action<int>? progress = null, Action<string>? onFailure = null)
    {
        var total = new SimulationReport();
        var gate = new object();
        var done = 0;
        var started = System.Diagnostics.Stopwatch.StartNew();

        Parallel.For(
            0,
            options.Matches,
            new ParallelOptions { MaxDegreeOfParallelism = options.Threads },
            index =>
            {
                var report = RunMatch(index, options);
                lock (gate)
                {
                    total.Merge(report);
                    foreach (var failure in report.Failures)
                    {
                        onFailure?.Invoke(failure);
                    }
                    done++;
                    progress?.Invoke(done);
                }
            });

        total.Elapsed = started.Elapsed;
        return total;
    }

    /// <summary>Одна партія. Налаштування змінюються за номером: режим, куітан, акадора, місця, рівні ботів.</summary>
    public static SimulationReport RunMatch(int index, SimulationOptions options)
    {
        var report = new SimulationReport { Matches = 1 };
        var seed = options.FirstSeed + index;
        var settings = new GameSettings
        {
            Mode = index % 2 == 1 ? GameMode.Hanchan : GameMode.Tonsen,
            Kuitan = index % 4 != 3,
            RedFives = index % 3 == 0,
            Seed = seed,
            HumanSeat = index % 4,
            StartingDealerSeat = index / 4 % 4,
        };

        try
        {
            Play(index, seed, settings, options, report);
        }
        catch (Exception ex)
        {
            report.Failures.Add($"seed {seed} (партія #{index}): {ex.GetType().Name}: {ex.Message} | {FirstFrames(ex)}");
        }

        return report;
    }

    private static void Play(int index, int seed, GameSettings settings, SimulationOptions options, SimulationReport report)
    {
        var match = new Match(settings);
        var controller = new GameController(
            match,
            seat => BotFactory.Create((BotLevel)((index + seat) % 3), new Random((seed * 31) + seat)),
            autoplayHuman: true);
        var tracker = new EventTracker(report, match, settings.StartingPoints * Round.PlayerCount);
        controller.EventRaised += tracker.OnEvent;

        var rounds = 0;
        while (true)
        {
            if (++rounds > options.MaxRoundsPerMatch)
            {
                throw new InvariantViolation($"Партія не завершується: понад {options.MaxRoundsPerMatch} раундів.");
            }

            controller.StartNextRound();
            var steps = 0;
            while (controller.State == ControllerState.Running)
            {
                controller.Step();
                steps++;
                report.Steps++;
                if (steps > options.MaxStepsPerRound)
                {
                    throw new InvariantViolation($"Раунд {rounds} не завершується: понад {options.MaxStepsPerRound} кроків.");
                }

                if (steps % options.CheckEvery == 0 && controller.Round is { IsEnded: false } round)
                {
                    Invariants.CheckRound(round);
                }
            }

            if (controller.State == ControllerState.MatchEnded)
            {
                break;
            }

            if (controller.State != ControllerState.RoundEnded)
            {
                throw new InvariantViolation($"Несподіваний стан контролера: {controller.State}.");
            }
        }

        tracker.OnMatchFinished(rounds);
    }

    private static string FirstFrames(Exception ex) =>
        string.Join(" <- ", (ex.StackTrace ?? string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Take(4)
            .Select(line => line.Trim().Replace("at ", string.Empty)));
}

/// <summary>Інваріанти, які мають виконуватись на кожному кроці гри.</summary>
public static class Invariants
{
    public static void CheckRound(Round round)
    {
        var ids = new List<int>(Tile.Count);
        foreach (var player in round.Players)
        {
            var expectedHand = Round.HandSize - (3 * player.Melds.Count) +
                               (round.Phase == TurnPhase.Discard && player.Seat == round.CurrentSeat ? 1 : 0);
            if (player.Hand.Count != expectedHand)
            {
                throw new InvariantViolation(
                    $"Гравець {player.Seat}: у руці {player.Hand.Count} кісток, очікувалось {expectedHand} " +
                    $"(злиттів {player.Melds.Count}, фаза {round.Phase}, ходить {round.CurrentSeat}).");
            }

            ids.AddRange(player.Hand.Select(t => t.Id));
            ids.AddRange(player.Melds.SelectMany(m => m.Tiles).Select(t => t.Id));
            ids.AddRange(player.Discards.Where(d => !d.Called).Select(d => d.Tile.Id));
        }

        if (ids.Count != ids.Distinct().Count())
        {
            throw new InvariantViolation("Одна кістка зустрічається двічі.");
        }

        var total = ids.Count + round.Wall.RemainingLive + Wall.DeadWallSize;
        if (total != Tile.Count)
        {
            throw new InvariantViolation($"Кісток усього {total}, має бути {Tile.Count} (у грі {ids.Count}, у стіні {round.Wall.RemainingLive}).");
        }

        if (round.Wall.RevealedDoraCount > Wall.MaxDoraIndicators || round.Wall.RinshanDrawn > Wall.MaxRinshanTiles)
        {
            throw new InvariantViolation("Забагато індикаторів дори або Канів.");
        }

        foreach (var player in round.Players)
        {
            if (player.Points < 0)
            {
                throw new InvariantViolation($"Гравець {player.Seat} має від'ємні очки посеред раунду: {player.Points}.");
            }
        }
    }
}

/// <summary>Слухає події контролера: збирає статистику й перевіряє підсумки раундів.</summary>
internal sealed class EventTracker
{
    private readonly SimulationReport _report;
    private readonly Match _match;
    private int _expectedTotal;

    public EventTracker(SimulationReport report, Match match, int startingTotal)
    {
        _report = report;
        _match = match;
        _expectedTotal = startingTotal;
    }

    public void OnEvent(GameEvent e)
    {
        switch (e.Type)
        {
            case GameEventType.Discarded when e.Riichi:
                _report.Riichi++;
                break;
            case GameEventType.Called when e.Meld is { } meld:
                _report.Calls[meld.Kind] = _report.Calls.GetValueOrDefault(meld.Kind) + 1;
                break;
            case GameEventType.ClosedKan:
                _report.ClosedKan++;
                break;
            case GameEventType.AddedKan:
                _report.AddedKan++;
                break;
            case GameEventType.RoundEnded:
                OnRoundEnded(e.Result ?? throw new InvariantViolation("RoundEnded без результату."));
                break;
        }
    }

    private void OnRoundEnded(RoundResult result)
    {
        var round = _match.CurrentRound!;
        var sticks = round.RiichiSticks;
        _report.Rounds++;

        if (result.PointDeltas is not { } deltas || deltas.Count != Round.PlayerCount)
        {
            throw new InvariantViolation("У результаті раунду немає зміни очок по 4 місцях.");
        }

        if (result.Outcome == RoundOutcome.ExhaustiveDraw)
        {
            _report.Draws++;
            if (deltas.Sum() != 0)
            {
                throw new InvariantViolation($"Нічия: сума виплат {deltas.Sum()}, має бути 0.");
            }

            _expectedTotal -= sticks * Round.RiichiStake; // ставки Риити при нічиї зникають
        }
        else
        {
            var winner = result.WinnerSeat ?? throw new InvariantViolation("Перемога без переможця.");
            var score = result.Score ?? throw new InvariantViolation("Перемога без підрахунку очок.");
            if (score.Yaku.Count == 0 || score.Han < 1)
            {
                throw new InvariantViolation($"Перемога без яку (хани {score.Han}).");
            }

            if (result.FromSeat is { } from)
            {
                _report.Ron++;
                if (from == winner)
                {
                    throw new InvariantViolation("Рон на власний скид переможця у ролі скидаючого.");
                }

                if (deltas[from] >= 0)
                {
                    throw new InvariantViolation("Той, хто скинув виграшну кістку, нічого не заплатив.");
                }
            }
            else
            {
                _report.Tsumo++;
            }

            if (deltas[winner] <= 0 || deltas.Sum() != sticks * Round.RiichiStake)
            {
                throw new InvariantViolation($"Перемога: виплати {string.Join('/', deltas)}, ставок Риити {sticks}.");
            }

            if (score.YakumanCount > 0)
            {
                _report.Yakuman++;
            }

            _report.MaxHan = Math.Max(_report.MaxHan, score.Han);
            foreach (var yaku in score.Yaku)
            {
                _report.YakuCounts[yaku.Name] = _report.YakuCounts.GetValueOrDefault(yaku.Name) + 1;
            }
        }

        var actual = _match.Players.Sum(p => p.Points);
        if (actual != _expectedTotal)
        {
            throw new InvariantViolation($"Сума очок {actual}, очікувалась {_expectedTotal} (після раунду {_report.Rounds}).");
        }
    }

    public void OnMatchFinished(int rounds)
    {
        _report.MatchesCompleted++;
        _report.MaxRoundsInMatch = Math.Max(_report.MaxRoundsInMatch, rounds);
        if (_match.EndReason == MatchEndReason.PlayerOutOfPoints)
        {
            _report.EndedByBankruptcy++;
        }
        else
        {
            _report.EndedByRounds++;
        }

        if (_match.RotationCount > _match.Settings.TotalRounds)
        {
            throw new InvariantViolation($"Дилер змінився {_match.RotationCount} разів при ліміті {_match.Settings.TotalRounds}.");
        }
    }
}
