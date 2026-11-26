namespace Ipatsu.Core;

public enum MatchEndReason
{
    /// Зіграно всі раунди
    RoundsCompleted,
    /// У когось закінчились очки
    PlayerOutOfPoints,
}

/// Ігрова партія
public sealed class Match
{
    private readonly Random _random;
    private IReadOnlyList<TileKind>? _riggedHumanHand;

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
                ? new Player(seat, Loc.T("Гравець"), PlayerKind.Human, Settings.StartingPoints)
                : new Player(seat, Loc.T("Бот {0}", botNumber++), PlayerKind.Bot, Settings.StartingPoints));
        }

        Players = players;
    }

    public GameSettings Settings { get; }

    public IReadOnlyList<Player> Players { get; }

    /// Скільки разів змінився дилер
    public int RotationCount { get; private set; }

    public int DealerSeat => (Settings.StartingDealerSeat + RotationCount) % Round.PlayerCount;

    /// Вітер раунду
    public TileKind RoundWind =>
        RotationCount < Round.PlayerCount ? TileKind.East : TileKind.South;

    public Round? CurrentRound { get; private set; }

    public bool IsOver { get; private set; }

    public MatchEndReason? EndReason { get; private set; }

    /// 13 різних кісток Кокуші мусо
    public static IReadOnlyList<TileKind> ThirteenOrphans() =>
        TileKind.All().Where(k => k.IsTerminalOrHonor).ToList();

    /// Пасхалка: у найближчому раунді людина отримає саме ці 13 кісток. Діє один раунд, далі роздача звичайна.
    public void RigHumanStartingHand(IReadOnlyList<TileKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        if (kinds.Count != Round.HandSize)
        {
            throw new ArgumentException("Потрібно рівно 13 кісток.", nameof(kinds));
        }

        _riggedHumanHand = kinds.ToList();
    }

    /// Починає новий раунд з новою перемішаною стіною та роздачею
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
        if (_riggedHumanHand is { } rigged)
        {
            _riggedHumanHand = null;
            var turnsBeforeHuman = (Settings.HumanSeat - DealerSeat + Round.PlayerCount) % Round.PlayerCount;
            wall.Arrange(turnsBeforeHuman * Round.HandSize, rigged);
        }

        var round = new Round(Players, wall, DealerSeat, RoundWind, _random);
        round.Kuitan = Settings.Kuitan;
        round.Deal();
        CurrentRound = round;
        return round;
    }

    /// Завершення раунду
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

        pointDeltas ??= result.PointDeltas;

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
