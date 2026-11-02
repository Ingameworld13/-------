using Ipatsu.Core;

namespace Ipatsu.Tests;

public class ShantenBotTests
{
    private static Round Play(int seed, IBot[] bots)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"Bot{i}", PlayerKind.Bot, 25000))
            .ToList();
        var round = new Round(players, Wall.CreateShuffled(seed), 0, TileKind.East, new Random(seed));
        round.Deal();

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
                    else if (bots[seat].ChooseKan(round, seat) is { } kan)
                    {
                        round.DeclareClosedKan(kan);
                    }
                    else if (bots[seat].ChooseRiichi(round, seat) is { } riichiTile)
                    {
                        round.DeclareRiichi(riichiTile);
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

        return round;
    }

    [Fact]
    public void ChosenDiscard_HasMinimalShanten_AndIsFromHand()
    {
        for (var seed = 1; seed <= 50; seed++)
        {
            var players = Enumerable.Range(0, 4)
                .Select(i => new Player(i, $"Bot{i}", PlayerKind.Bot, 25000))
                .ToList();
            var round = new Round(players, Wall.CreateShuffled(seed), 0, TileKind.East, new Random(seed));
            round.Deal();

            var player = round.CurrentPlayer;
            var tile = new ShantenBot(new Random(seed)).ChooseDiscard(round, round.CurrentSeat);
            Assert.True(player.HasTile(tile));

            int After(Tile t)
            {
                var counts = TileCounts.From(player.Hand);
                counts.Remove(t.Kind);
                return HandAnalyzer.Shanten(counts);
            }

            var min = player.Hand.Min(After);
            Assert.Equal(min, After(tile));
        }
    }

    [Fact]
    public void FourShantenBots_FinishManyRounds()
    {
        for (var seed = 1; seed <= 30; seed++)
        {
            var bots = Enumerable.Range(0, 4).Select(i => (IBot)new ShantenBot(new Random(seed * 10 + i))).ToArray();
            Assert.NotNull(Play(seed, bots).Result);
        }
    }

    [Fact]
    public void ShantenBot_BeatsThreeRandomBots_OverManyRounds()
    {
        var delta = 0;
        for (var seed = 1; seed <= 100; seed++)
        {
            var bots = new IBot[]
            {
                new ShantenBot(new Random(seed)),
                new RandomBot(new Random(seed + 1000)),
                new RandomBot(new Random(seed + 2000)),
                new RandomBot(new Random(seed + 3000)),
            };
            delta += Play(seed, bots).Result!.PointDeltas?[0] ?? 0;
        }

        Assert.True(delta > 0, $"Сумарний результат ShantenBot: {delta}");
    }
}