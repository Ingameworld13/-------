namespace Ipatsu.Core;

public enum GameEventType
{
    /// <summary>Роздано новий раунд (Seat — дилер).</summary>
    RoundStarted,

    /// <summary>Гравець узяв кістку зі стіни (Tile — яку).</summary>
    Drew,

    /// <summary>Гравець скинув кістку (Riichi — чи з оголошенням Риити).</summary>
    Discarded,

    /// <summary>Гравець вкрав скид: Ти/Пон/Кан (Meld — новий набір).</summary>
    Called,

    /// <summary>Закритий Кан зі свого ходу.</summary>
    ClosedKan,

    /// <summary>Кан з відкритого Пона.</summary>
    AddedKan,

    /// <summary>Раунд завершено (Result; Seat — переможець або -1 при нічиї). Очки вже застосовано до гравців.</summary>
    RoundEnded,

    /// <summary>Партію завершено (Match.EndReason).</summary>
    MatchEnded,
}

/// <summary>Подія партії для UI: анімації, лог, звуки.</summary>
public sealed record GameEvent(
    GameEventType Type,
    int Seat,
    Tile? Tile = null,
    bool Riichi = false,
    Meld? Meld = null,
    RoundResult? Result = null);

public enum ControllerState
{
    NotStarted,

    /// <summary>Контролер може виконувати кроки (<see cref="GameController.Step"/>).</summary>
    Running,

    /// <summary>Чекаємо ходу людини: скид, Цумо, Кан, Риити.</summary>
    WaitingForHumanTurn,

    /// <summary>Чекаємо реакції людини на скид (Ти, Пон, Кан, Рон або пас).</summary>
    WaitingForHumanReaction,

    /// <summary>Раунд завершено, очки застосовано; далі <see cref="GameController.StartNextRound"/>.</summary>
    RoundEnded,

    MatchEnded,
}
