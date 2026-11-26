namespace Ipatsu.Core;

public enum GameEventType
{
    /// Роздано новий раунд (Seat — дилер).
    RoundStarted,
    /// Гравець узяв кістку зі стіни (Tile — яку).
    Drew,
    /// Гравець скинув кістку (Riichi — чи з оголошенням Риити).
    Discarded,
    /// Гравець вкрав скид: Ти/Пон/Кан (Meld — новий набір).
    Called,
    /// Закритий Кан зі свого ходу.
    ClosedKan,
    /// Кан з відкритого Пона.
    AddedKan,
    /// Раунд завершено (Result; Seat — переможець або -1 при нічиї).
    RoundEnded,
    /// Партію завершено (Match.EndReason).
    MatchEnded,
}

/// Подія партії для UI: анімації, лог, звуки.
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
    /// Контролер може виконувати кроки.
    Running,
    /// Чекаємо ходу людини: скид, Цумо, Кан, Риити.
    WaitingForHumanTurn,
    /// Чекаємо реакції людини на скид (Ти, Пон, Кан, Рон або пас).
    WaitingForHumanReaction,
    /// Раунд завершено, очки застосовано;
    RoundEnded,
    MatchEnded,
}
