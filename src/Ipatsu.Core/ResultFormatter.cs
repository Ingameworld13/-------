namespace Ipatsu.Core;

/// <summary>Д5. Текстове подання результатів раунду для екрана результатів (без залежності від UI).</summary>
public static class ResultFormatter
{
    public static string LimitName(LimitKind limit) => limit switch
    {
        LimitKind.Mangan => "Манган",
        LimitKind.Haneman => "Ханеман",
        LimitKind.Baiman => "Байман",
        LimitKind.Sanbaiman => "Санбайман",
        LimitKind.KazoeYakuman => "Казое-ятьюман",
        LimitKind.Yakuman => "Ятьюман",
        _ => string.Empty,
    };

    /// <summary>Заголовок: «Цумо: …», «Рон: … виграє на скиді …» або «Нічия».</summary>
    public static string Headline(IReadOnlyList<Player> players, RoundResult result)
    {
        if (result.Outcome == RoundOutcome.ExhaustiveDraw)
        {
            return "Нічия (кістки закінчились)";
        }

        var winner = players[result.WinnerSeat!.Value].Name;
        return result.FromSeat is { } from
            ? $"Рон: {winner} виграє на скиді гравця {players[from].Name}"
            : $"Цумо: {winner}";
    }

    /// <summary>Рядки таблиці яку: комбінації, потім дора, ура-дора й акадора (якщо є).</summary>
    public static IReadOnlyList<(string Name, string Han)> YakuRows(WinScore score)
    {
        var rows = new List<(string Name, string Han)>();
        foreach (var yaku in score.Yaku)
        {
            var han = yaku.IsYakuman
                ? (yaku.YakumanCount > 1 ? $"ятьюман ×{yaku.YakumanCount}" : "ятьюман")
                : $"{yaku.Han} хан";
            rows.Add((yaku.Name, han));
        }

        if (score.DoraCount > 0)
        {
            rows.Add(("Дора", $"{score.DoraCount} хан"));
        }

        if (score.UraDoraCount > 0)
        {
            rows.Add(("Ура-дора", $"{score.UraDoraCount} хан"));
        }

        if (score.RedFiveCount > 0)
        {
            rows.Add(("Акадора (червоні п'ятірки)", $"{score.RedFiveCount} хан"));
        }

        return rows;
    }

    /// <summary>Підсумок: «5 хан 30 фу — Манган» або «Ятьюман».</summary>
    public static string ScoreLine(WinScore score)
    {
        if (score.YakumanCount > 0)
        {
            return score.YakumanCount > 1 ? $"{score.YakumanCount}× ятьюман" : "Ятьюман";
        }

        var line = $"{score.Han} хан {score.Fu} фу";
        return score.Limit == LimitKind.None ? line : $"{line} — {LimitName(score.Limit)}";
    }

    /// <summary>Зміна очок зі знаком: «+8000», «-2600», «0».</summary>
    public static string SignedPoints(int delta) =>
        delta > 0 ? $"+{delta}" : delta < 0 ? $"-{-delta}" : "0";

    public static string MatchEndReasonText(MatchEndReason? reason) => reason switch
    {
        MatchEndReason.RoundsCompleted => "Зіграно всі раунди",
        MatchEndReason.PlayerOutOfPoints => "У когось закінчились очки",
        _ => "Партію завершено",
    };

    /// <summary>Підсумкова таблиця: місця за очками (за рівності — за порядком місць).</summary>
    public static IReadOnlyList<Player> Standings(IReadOnlyList<Player> players) =>
        players.OrderByDescending(p => p.Points).ThenBy(p => p.Seat).ToList();
}
