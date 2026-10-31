namespace Ipatsu.Core;

public enum ReactionType
{
    Pass,
    Chi,
    Pon,
    Kan,
    Ron,
}

/// <summary>Варіант Ти: дві кістки з руки, які разом зі скинутою утворюють послідовність.</summary>
public readonly record struct ChiOption(TileKind A, TileKind B);

/// <summary>Відповідь гравця на чужий скид.</summary>
public sealed record Reaction(ReactionType Type, TileKind? A = null, TileKind? B = null)
{
    public static Reaction Pass { get; } = new(ReactionType.Pass);

    public static Reaction Pon { get; } = new(ReactionType.Pon);

    public static Reaction Kan { get; } = new(ReactionType.Kan);

    public static Reaction Ron { get; } = new(ReactionType.Ron);

    public static Reaction Chi(TileKind a, TileKind b) => new(ReactionType.Chi, a, b);
}

/// <summary>Що гравець може зробити зі щойно скинутою кісткою.</summary>
public sealed record ReactionOptions(IReadOnlyList<ChiOption> Chi, bool CanPon, bool CanKan, bool CanRon)
{
    public static ReactionOptions None { get; } = new(Array.Empty<ChiOption>(), false, false, false);

    public bool Any => Chi.Count > 0 || CanPon || CanKan || CanRon;

    public bool Allows(Reaction reaction) => reaction.Type switch
    {
        ReactionType.Pass => true,
        ReactionType.Pon => CanPon,
        ReactionType.Kan => CanKan,
        ReactionType.Ron => CanRon,
        ReactionType.Chi => reaction.A is { } a && reaction.B is { } b &&
                            Chi.Any(o => (o.A == a && o.B == b) || (o.A == b && o.B == a)),
        _ => false,
    };
}
