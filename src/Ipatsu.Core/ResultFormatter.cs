namespace Ipatsu.Core;

/// Подання результатів раунду для екрана результатів
public static class ResultFormatter
{
    public static string LimitName(LimitKind limit) => limit switch
    {
        LimitKind.Mangan => Loc.T("Манган"),
        LimitKind.Haneman => Loc.T("Ханеман"),
        LimitKind.Baiman => Loc.T("Байман"),
        LimitKind.Sanbaiman => Loc.T("Санбайман"),
        LimitKind.KazoeYakuman => Loc.T("Казое-ятьюман"),
        LimitKind.Yakuman => Loc.T("Ятьюман"),
        _ => string.Empty,
    };

    /// Заголовок: "Цумо: …", "Рон: … виграє на скиді …" або "Нічия"
    public static string Headline(IReadOnlyList<Player> players, RoundResult result)
    {
        if (result.Outcome == RoundOutcome.ExhaustiveDraw)
        {
            return Loc.T("Нічия (кістки закінчились)");
        }

        var winner = players[result.WinnerSeat!.Value].Name;
        return result.FromSeat is { } from
            ? Loc.T("Рон: {0} виграє на скиді гравця {1}", winner, players[from].Name)
            : Loc.T("Цумо: {0}", winner);
    }

    /// Рядки таблиці яку: комбінації, потім дора, ура-дора й акадора
    public static IReadOnlyList<(string Name, string Han)> YakuRows(WinScore score)
    {
        var rows = new List<(string Name, string Han)>();
        foreach (var yaku in score.Yaku)
        {
            var han = yaku.IsYakuman
                ? (yaku.YakumanCount > 1 ? Loc.T("ятьюман ×{0}", yaku.YakumanCount) : Loc.T("ятьюман"))
                : Loc.T("{0} хан", yaku.Han);
            rows.Add((yaku.Name, han));
        }

        if (score.DoraCount > 0)
        {
            rows.Add((Loc.T("Дора"), Loc.T("{0} хан", score.DoraCount)));
        }

        if (score.UraDoraCount > 0)
        {
            rows.Add((Loc.T("Ура-дора"), Loc.T("{0} хан", score.UraDoraCount)));
        }

        if (score.RedFiveCount > 0)
        {
            rows.Add((Loc.T("Акадора (червоні п'ятірки)"), Loc.T("{0} хан", score.RedFiveCount)));
        }

        return rows;
    }

    /// Підсумок: "5 хан 30 фу — Манган" або "Ятьюман"
    public static string ScoreLine(WinScore score)
    {
        if (score.YakumanCount > 0)
        {
            return score.YakumanCount > 1 ? Loc.T("{0}× ятьюман", score.YakumanCount) : Loc.T("Ятьюман");
        }

        var line = Loc.T("{0} хан {1} фу", score.Han, score.Fu);
        return score.Limit == LimitKind.None ? line : $"{line} — {LimitName(score.Limit)}";
    }

    /// Зміна очок зі знаком "+" або "-"
    public static string SignedPoints(int delta) =>
        delta > 0 ? $"+{delta}" : delta < 0 ? $"-{-delta}" : "0";

    public static string MatchEndReasonText(MatchEndReason? reason) => reason switch
    {
        MatchEndReason.RoundsCompleted => Loc.T("Зіграно всі раунди"),
        MatchEndReason.PlayerOutOfPoints => Loc.T("У когось закінчились очки"),
        _ => Loc.T("Партію завершено"),
    };

    /// Підсумкова таблиця: місця за очками
    public static IReadOnlyList<Player> Standings(IReadOnlyList<Player> players) =>
        players.OrderByDescending(p => p.Points).ThenBy(p => p.Seat).ToList();
}
