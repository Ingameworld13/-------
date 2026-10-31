namespace Ipatsu.Core;

/// <summary>Правила наборів: ти, пон, кан, пара.</summary>
public static class SetRules
{
    /// <summary>Ти: три кістки однієї числової масті з послідовними номіналами (9 і 1 не з'єднуються).</summary>
    public static bool IsSequence(IReadOnlyList<TileKind> kinds)
    {
        if (kinds.Count != 3 || !kinds.All(k => k.IsNumbered) || kinds.Any(k => k.Suit != kinds[0].Suit))
        {
            return false;
        }

        var values = kinds.Select(k => k.Value).OrderBy(v => v).ToArray();
        return values[1] == values[0] + 1 && values[2] == values[1] + 1;
    }

    public static bool IsSequence(TileKind a, TileKind b, TileKind c) => IsSequence(new[] { a, b, c });

    /// <summary>Пон: три однакові кістки.</summary>
    public static bool IsTriplet(IReadOnlyList<TileKind> kinds) =>
        kinds.Count == 3 && kinds.All(k => k == kinds[0]);

    /// <summary>Кан: чотири однакові кістки.</summary>
    public static bool IsQuad(IReadOnlyList<TileKind> kinds) =>
        kinds.Count == 4 && kinds.All(k => k == kinds[0]);

    /// <summary>Пара: дві однакові кістки.</summary>
    public static bool IsPair(IReadOnlyList<TileKind> kinds) =>
        kinds.Count == 2 && kinds[0] == kinds[1];

    /// <summary>
    /// Чи можна скинуту кістку <paramref name="discarded"/> забрати на Ти разом з двома кістками з руки
    /// (кістки руки — у будь-якому порядку).
    /// </summary>
    public static bool FormsSequence(TileKind discarded, TileKind handA, TileKind handB) =>
        IsSequence(discarded, handA, handB);
}
