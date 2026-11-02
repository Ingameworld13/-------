namespace Ipatsu.Core;

/// <summary>Рішення бота за столом. Реалізації не змінюють стан раунду самі: лише повертають вибір.</summary>
public interface IBot
{
    /// <summary>Чи оголошувати Цумо (викликається, коли <see cref="Round.CanTsumo"/> істинне).</summary>
    bool ShouldTsumo(Round round, int seat);

    /// <summary>Яку кістку скинути у фазі Discard.</summary>
    Tile ChooseDiscard(Round round, int seat);

    /// <summary>Відповідь на чужий скид; повинна бути дозволена <see cref="ReactionOptions.Allows"/>.</summary>
    Reaction ChooseReaction(Round round, int seat);
}