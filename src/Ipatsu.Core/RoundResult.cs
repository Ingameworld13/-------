namespace Ipatsu.Core;

public enum RoundOutcome
{
    /// <summary>Хтось виграв (Рон або Цумо).</summary>
    Win,

    /// <summary>Кістки закінчились, ніхто не виграв (нічия).</summary>
    ExhaustiveDraw,
}

/// <param name="Outcome">Чим закінчився раунд.</param>
/// <param name="WinnerSeat">Місце переможця (для нічиї — null).</param>
/// <param name="FromSeat">Для Рон — місце гравця, що скинув виграшну кістку; для Цумо та нічиї — null.</param>
/// <param name="WinningTile">Виграшна кістка (якщо відома).</param>
/// <param name="Score">Яку, хани, фу та ліміт (якщо підраховано).</param>
/// <param name="PointDeltas">Зміни очок по місцях 0..3 (з урахуванням ставок Риити, які забирає переможець).</param>
public sealed record RoundResult(
    RoundOutcome Outcome,
    int? WinnerSeat = null,
    int? FromSeat = null,
    Tile? WinningTile = null,
    WinScore? Score = null,
    IReadOnlyList<int>? PointDeltas = null);
