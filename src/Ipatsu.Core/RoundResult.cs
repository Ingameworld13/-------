namespace Ipatsu.Core;

public enum RoundOutcome
{
    /// <summary>Хтось виграв (Рон або Цумо).</summary>
    Win,

    /// <summary>Кістки закінчились, ніхто не виграв (нічия).</summary>
    ExhaustiveDraw,
}

public sealed record RoundResult(RoundOutcome Outcome, int? WinnerSeat = null);
