namespace Ipatsu.Core;

/// Рішення бота
public interface IBot
{
    /// Чи оголошувати Цумо
    bool ShouldTsumo(Round round, int seat);
    /// Яку кістку скинути у фазі Discard
    Tile ChooseDiscard(Round round, int seat);
    /// Відповідь на чужий скид
    Reaction ChooseReaction(Round round, int seat);
    /// Кан у свій хід (закритий або з Пона)
    TileKind? ChooseKan(Round round, int seat) => null;
    /// Скид з оголошенням Риити
    Tile? ChooseRiichi(Round round, int seat) => null;
}