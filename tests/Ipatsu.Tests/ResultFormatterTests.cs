using Ipatsu.Core;
using Xunit;

namespace Ipatsu.Tests;

public class ResultFormatterTests
{
    private static List<Player> Players() => new()
    {
        new Player(0, "Ви", PlayerKind.Human, 25000),
        new Player(1, "Бот 1", PlayerKind.Bot, 25000),
        new Player(2, "Бот 2", PlayerKind.Bot, 25000),
        new Player(3, "Бот 3", PlayerKind.Bot, 25000),
    };

    private static WinScore Score(int han, int fu, LimitKind limit, int yakuman = 0, params YakuEntry[] yaku) =>
        new(WinShape.Standard, yaku, 0, 0, 0, han, fu, yakuman, limit, 0);

    [Fact]
    public void Headline_Tsumo_Ron_Draw()
    {
        var players = Players();
        Assert.Equal("Цумо: Ви", ResultFormatter.Headline(players, new RoundResult(RoundOutcome.Win, WinnerSeat: 0)));
        Assert.Equal(
            "Рон: Бот 2 виграє на скиді гравця Ви",
            ResultFormatter.Headline(players, new RoundResult(RoundOutcome.Win, WinnerSeat: 2, FromSeat: 0)));
        Assert.StartsWith("Нічия", ResultFormatter.Headline(players, new RoundResult(RoundOutcome.ExhaustiveDraw)));
    }

    [Fact]
    public void ScoreLine_ShowsHanFuAndLimit()
    {
        Assert.Equal("3 хан 40 фу", ResultFormatter.ScoreLine(Score(3, 40, LimitKind.None)));
        Assert.Equal("5 хан 30 фу — Манган", ResultFormatter.ScoreLine(Score(5, 30, LimitKind.Mangan)));
        Assert.Equal("Ятьюман", ResultFormatter.ScoreLine(Score(13, 0, LimitKind.Yakuman, yakuman: 1)));
        Assert.Equal("2× ятьюман", ResultFormatter.ScoreLine(Score(26, 0, LimitKind.Yakuman, yakuman: 2)));
    }

    [Fact]
    public void YakuRows_AppendDoraUraAndRedFives()
    {
        var score = new WinScore(
            WinShape.Standard,
            new[] { new YakuEntry("Риити", 1), new YakuEntry("Ятьюман-тест", 13, 1) },
            DoraCount: 2,
            UraDoraCount: 1,
            RedFiveCount: 1,
            Han: 17,
            Fu: 30,
            YakumanCount: 1,
            Limit: LimitKind.Yakuman,
            BasePoints: 8000);

        var rows = ResultFormatter.YakuRows(score);

        Assert.Equal(("Риити", "1 хан"), rows[0]);
        Assert.Equal(("Ятьюман-тест", "ятьюман"), rows[1]);
        Assert.Equal(("Дора", "2 хан"), rows[2]);
        Assert.Equal(("Ура-дора", "1 хан"), rows[3]);
        Assert.Equal(("Акадора (червоні п'ятірки)", "1 хан"), rows[4]);
    }

    [Fact]
    public void YakuRows_OmitZeroBonusRows()
    {
        var rows = ResultFormatter.YakuRows(Score(1, 30, LimitKind.None, 0, new YakuEntry("Пінфу", 1)));
        Assert.Single(rows);
    }

    [Theory]
    [InlineData(8000, "+8000")]
    [InlineData(-2600, "-2600")]
    [InlineData(0, "0")]
    public void SignedPoints_FormatsSign(int delta, string expected) =>
        Assert.Equal(expected, ResultFormatter.SignedPoints(delta));

    [Fact]
    public void Standings_SortByPointsThenSeat()
    {
        var players = Players();
        players[2].Points = 40000;
        players[1].Points = 25000;
        players[3].Points = 10000;

        var order = ResultFormatter.Standings(players).Select(p => p.Seat).ToArray();

        Assert.Equal(new[] { 2, 0, 1, 3 }, order);
    }
}
