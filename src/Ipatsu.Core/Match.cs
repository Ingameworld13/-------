namespace Ipatsu.Core;

public enum MatchEndReason
{
    /// <summary>Зіграно всі раунди обраного режиму (4 у Тонсен, 8 у Ханчан).</summary>
    RoundsCompleted,

    /// <summary>У когось закінчились очки (0 і менше).</summary>
    PlayerOutOfPoints,
}

/// <summary>
/// Партія: чотири гравці, режим (Тонсен/Ханчан), дилер і вітер раунду.
/// Дилер змінюється лише тоді, коли в раунді виграє інший гравець; інакше (виграш дилера, нічия) він лишається.
/// </summary>
public sealed class Match
{
    private readonly Random _random;

    public Match(GameSettings? settings = null)
    {
        Settings = settings ?? new GameSettings();

        if (Settings.HumanSeat is < 0 or >= Round.PlayerCount ||
            Settings.StartingDealerSeat is < 0 or >= Round.PlayerCount)
        {
            throw new ArgumentException("Місце користувача та дилера має бути 0..3.", nameof(settings));
        }

        _random = Settings.Seed is { } seed ? new Random(seed) : new Random();

        var players = new List<Player>(Round.PlayerCount);
        var botNumber = 1;
        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            players.Add(seat == Settings.HumanSeat
                ? new Player(seat, "Гравець", PlayerKind.Human, Settings.StartingPoints)
                : new Player(seat, $"Бот {botNumber++}", PlayerKind.Bot, Settings.StartingPoints));
        }

        Players = players;
    }

    public GameSettings Settings { get; }

    public IReadOnlyList<Player> Players { get; }

    /// <summary>Скільки разів змінився дилер (скільки раундів «відіграно»).</summary>
    public int RotationCount { get; private set; }

    public int DealerSeat => (Settings.StartingDealerSeat + RotationCount) % Round.PlayerCount;

    /// <summary>Вітер раунду: схід для перших 4 раундів, у Ханчані далі — південь.</summary>
    public TileKind RoundWind =>
        RotationCount < Round.PlayerCount ? TileKind.East : TileKind.South;

    public Round? CurrentRound { get; private set; }

    public bool IsOver { get; private set; }

    public MatchEndReason? EndReason { get; private set; }

    /// <summary>Починає новий раунд з новою перемішаною стіною та роздачею.</summary>
    public Round StartRound()
    {
        if (IsOver)
        {
            throw new InvalidOperationException("Партію завершено.");
        }

        if (CurrentRound is { IsEnded: false })
        {
            throw new InvalidOperationException("Поточний раунд ще не завершено.");
        }

        foreach (var player in Players)
        {
            player.ResetForRound();
        }

        var wall = new Wall(TileSet.CreateFullSet(Settings.RedFives), _random);
        var round = new Round(Players, wall, DealerSeat, RoundWind, _random);
        round.Deal();
        CurrentRound = round;
        return round;
    }

    /// <summary>
    /// Завершує раунд: застосовує зміни очок (по одному числу на місце), визначає нового дилера
    /// і перевіряє умови завершення партії.
    /// </summary>
    public void FinishRound(IReadOnlyList<int>? pointDeltas = null)
    {
        if (CurrentRound is not { IsEnded: true, Result: { } result })
        {
            throw new InvalidOperationException("Раунд ще не завершено.");
        }

        if (IsOver)
        {
            throw new InvalidOperationException("Партію завершено.");
        }

        if (pointDeltas is not null)
        {
            if (pointDeltas.Count != Round.PlayerCount)
            {
                throw new ArgumentException("Потрібно 4 значення — по одному на кожне місце.", nameof(pointDeltas));
            }

            for (var seat = 0; seat < Round.PlayerCount; seat++)
            {
                Players[seat].Points += pointDeltas[seat];
            }
        }

        if (result.Outcome == RoundOutcome.Win && result.WinnerSeat != CurrentRound.DealerSeat)
        {
            RotationCount++;
        }

        if (Players.Any(p => p.Points <= 0))
        {
            IsOver = true;
            EndReason = MatchEndReason.PlayerOutOfPoints;
        }
        else if (RotationCount >= Settings.TotalRounds)
        {
            IsOver = true;
            EndReason = MatchEndReason.RoundsCompleted;
        }

    }
}
