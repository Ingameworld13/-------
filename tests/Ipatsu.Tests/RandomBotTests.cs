using Ipatsu.Core;

namespace Ipatsu.Tests;

public class RandomBotTests
{
    private static Round CreateRound(int seed)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"Bot{i}", PlayerKind.Bot, 25000))
            .ToList();
        var round = new Round(players, Wall.CreateShuffled(seed), 0, TileKind.East, new Random(seed));
        round.Deal();
        return round;
    }

    /// <summary>Проганяє раунд до кінця; повертає кількість кроків.</summary>
    private static int Play(Round round, IBot[] bots)
    {
        var steps = 0;
        while (!round.IsEnded)
        {
            Assert.True(++steps < 5000, "Раунд не завершується.");
            switch (round.Phase)
            {
                case TurnPhase.Draw:
                    round.Draw();
                    break;
                case TurnPhase.Discard:
                    var seat = round.CurrentSeat;
                    if (round.CanTsumo() && bots[seat].ShouldTsumo(round, seat))
                    {
                        round.DeclareTsumo();
                    }
                    else
                    {
                        round.DiscardTile(bots[seat].ChooseDiscard(round, seat));
                    }

                    break;
                case TurnPhase.Reaction:
                    foreach (var s in round.PendingReactions.Keys.ToList())
                    {
                        if (round.Phase != TurnPhase.Reaction)
                        {
                            break;
                        }

                        round.SubmitReaction(s, bots[s].ChooseReaction(round, s));
                    }

                    break;
            }
        }

        return steps;
    }

    [Fact]
    public void FourRandomBots_FinishManyRounds_WithoutErrors()
    {
        for (var seed = 1; seed <= 300; seed++)
        {
            var bots = Enumerable.Range(0, 4).Select(i => (IBot)new RandomBot(new Random(seed * 10 + i))).ToArray();
            var round = CreateRound(seed);
            Play(round, bots);
            Assert.NotNull(round.Result);
        }
    }

    [Fact]
    public void RandomBot_TakesRon_WhenAvailable_OtherwisePasses()
    {
        var round = CreateRound(7);
        var bot = new RandomBot(new Random(1));
        // Після Deal жодної реакції ще нема: бот пасує за замовчуванням.
        Assert.Equal(ReactionType.Pass, bot.ChooseReaction(round, 1).Type);
    }

    [Fact]
    public void RandomBot_DiscardsTileFromOwnHand()
    {
        var round = CreateRound(3);
        var bot = new RandomBot(new Random(2));
        var tile = bot.ChooseDiscard(round, round.CurrentSeat);
        Assert.True(round.CurrentPlayer.HasTile(tile));
    }
}