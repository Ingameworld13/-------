using Ipatsu.Core;

namespace Ipatsu.Tests;

public class BotLevelTests
{
    private static TileKind K(string text) => TileKind.Parse(text);

    private static Round Create(string[] hands)
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"P{i}", PlayerKind.Bot, 25000))
            .ToList();
        var copies = new int[TileKind.Count];
        for (var seat = 0; seat < 4; seat++)
        {
            var list = TileKind.ParseMany(hands[seat]);
            for (var i = 0; i < list.Count; i++)
            {
                var tile = new Tile(list[i], copies[list[i].Index]++);
                players[seat].Receive(tile, isDraw: seat == 0 && i == list.Count - 1);
            }
        }

        var round = new Round(players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        round.StartFromPreparedHands(0, TurnPhase.Discard);
        return round;
    }

    [Theory]
    [InlineData(BotLevel.Easy)]
    [InlineData(BotLevel.Normal)]
    [InlineData(BotLevel.Hard)]
    public void EachLevel_PlaysWholeMatchWithoutErrors(BotLevel level)
    {
        var match = new Match(new GameSettings { Seed = 7 });
        var controller = new GameController(match, seat => BotFactory.Create(level, new Random(seat + 1)), autoplayHuman: true);

        var rounds = 0;
        while (controller.State != ControllerState.MatchEnded && rounds < 40)
        {
            if (controller.State is ControllerState.NotStarted or ControllerState.RoundEnded)
            {
                controller.StartNextRound();
            }

            controller.Advance();
            rounds++;
        }

        Assert.InRange(rounds, 1, 40);
    }

    [Fact]
    public void EasyBot_NeverDeclaresRiichi_NormalBotDoes()
    {
        // Тенпай з очікуванням 3p: у інших гравців немає 3p на виду, тож очікувань достатньо.
        const string tenpai14 = "123456789m 12p 11s 9s";
        const string junk = "9m 9p 9s E S W N Wh Rd Gr 4s 7s 3m";
        var round = Create(new[] { tenpai14, junk, junk, junk });

        Assert.NotNull(BotFactory.Create(BotLevel.Normal, new Random(1)).ChooseRiichi(round, 0));
        Assert.Null(BotFactory.Create(BotLevel.Easy, new Random(1)).ChooseRiichi(round, 0));
    }

    [Fact]
    public void HardBot_AgainstRiichi_DiscardsSafeTileInsteadOfEfficientOne()
    {
        // Рука далека від тенпай; суперник 1 у Риити і вже скидав 5s — це безпечна кістка.
        var round = Create(new[]
        {
            "1m 3m 5m 7m 9m 2p 4p 6p 8p 1s 3s 5s E 7s",
            "5s 9m 9p 9s S W N Wh Rd Gr 4m 8m 2m",
            "9m 9p 9s S W N Wh Rd Gr 4m 8m 2m 6m",
            "9m 9p 9s S W N Wh Rd Gr 4m 8m 2m 6m",
        });
        round.Players[1].DiscardFromHand(round.Players[1].Hand.First(t => t.Kind == K("5s")));
        round.Players[1].IsRiichi = true;

        var tile = BotFactory.Create(BotLevel.Hard, new Random(1)).ChooseDiscard(round, 0);

        Assert.Equal(K("5s"), tile.Kind);
    }

    [Fact]
    public void DisplayNames_AreInUkrainian()
    {
        Assert.Equal("Легкий", BotFactory.DisplayName(BotLevel.Easy));
        Assert.Equal("Середній", BotFactory.DisplayName(BotLevel.Normal));
        Assert.Equal("Важкий", BotFactory.DisplayName(BotLevel.Hard));
    }

    [Fact]
    public void UserSettings_BotLevel_SavesLoadsAndNormalizes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ipatsu_level_{Guid.NewGuid():N}.json");
        try
        {
            new UserSettings { BotLevel = BotLevel.Hard }.Save(path);
            Assert.Equal(BotLevel.Hard, UserSettings.Load(path).BotLevel);
        }
        finally
        {
            File.Delete(path);
        }

        Assert.Equal(BotLevel.Normal, new UserSettings { BotLevel = (BotLevel)99 }.Normalize().BotLevel);
        Assert.Equal(BotLevel.Normal, new UserSettings().BotLevel);
    }
}
