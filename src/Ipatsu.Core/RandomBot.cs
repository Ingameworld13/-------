namespace Ipatsu.Core;

/// Бот який завжди бере Рон і Цумо, ніколи не краде і не оголошує Риити, скидає випадкову кістку
public sealed class RandomBot : IBot
{
    private readonly Random _random;

    public RandomBot(Random? random = null) => _random = random ?? new Random();

    public bool ShouldTsumo(Round round, int seat) => true;

    public Tile ChooseDiscard(Round round, int seat)
    {
        var player = round.Players[seat];
        if (round.MustDiscardDrawnTile && player.LastDraw is { } drawn)
        {
            return drawn;
        }

        return player.Hand[_random.Next(player.Hand.Count)];
    }

    public Reaction ChooseReaction(Round round, int seat) =>
        round.GetReactionOptions(seat).CanRon ? Reaction.Ron : Reaction.Pass;
}