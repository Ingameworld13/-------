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

    /// <summary>Кан у свій хід (закритий або з Пона): вид кістки або null, якщо Кан не потрібен.</summary>
    TileKind? ChooseKan(Round round, int seat) => null;

    /// <summary>Скид з оголошенням Риити: кістка для скиду або null, якщо Риити не потрібне.</summary>
    Tile? ChooseRiichi(Round round, int seat) => null;
}