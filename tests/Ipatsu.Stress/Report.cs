using System.Text;
using Ipatsu.Core;

namespace Ipatsu.Stress;

public sealed class SimulationReport
{
    public int Matches { get; set; }

    public int MatchesCompleted { get; set; }

    public int EndedByRounds { get; set; }

    public int EndedByBankruptcy { get; set; }

    public int Rounds { get; set; }

    public int Tsumo { get; set; }

    public int Ron { get; set; }

    public int Draws { get; set; }

    public int Riichi { get; set; }

    public int ClosedKan { get; set; }

    public int AddedKan { get; set; }

    public int Yakuman { get; set; }

    public int MaxHan { get; set; }

    public int MaxRoundsInMatch { get; set; }

    public long Steps { get; set; }

    public TimeSpan Elapsed { get; set; }

    public Dictionary<MeldKind, int> Calls { get; } = new();

    public Dictionary<string, int> YakuCounts { get; } = new();

    public List<string> Failures { get; } = new();

    public void Merge(SimulationReport other)
    {
        Matches += other.Matches;
        MatchesCompleted += other.MatchesCompleted;
        EndedByRounds += other.EndedByRounds;
        EndedByBankruptcy += other.EndedByBankruptcy;
        Rounds += other.Rounds;
        Tsumo += other.Tsumo;
        Ron += other.Ron;
        Draws += other.Draws;
        Riichi += other.Riichi;
        ClosedKan += other.ClosedKan;
        AddedKan += other.AddedKan;
        Yakuman += other.Yakuman;
        MaxHan = Math.Max(MaxHan, other.MaxHan);
        MaxRoundsInMatch = Math.Max(MaxRoundsInMatch, other.MaxRoundsInMatch);
        Steps += other.Steps;
        foreach (var (kind, count) in other.Calls)
        {
            Calls[kind] = Calls.GetValueOrDefault(kind) + count;
        }

        foreach (var (name, count) in other.YakuCounts)
        {
            YakuCounts[name] = YakuCounts.GetValueOrDefault(name) + count;
        }

        Failures.AddRange(other.Failures);
    }

    public string ToText(int topYaku = 12)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Партій: {Matches}, завершено: {MatchesCompleted} (за раундами {EndedByRounds}, за очками {EndedByBankruptcy})");
        sb.AppendLine($"Раундів: {Rounds}, кроків: {Steps}, час: {Elapsed.TotalSeconds:F1} с, найдовша партія: {MaxRoundsInMatch} раундів");
        sb.AppendLine($"Перемог: {Tsumo + Ron} (Цумо {Tsumo}, Рон {Ron}), нічиїх: {Draws}, ятьюманів: {Yakuman}, макс. хан: {MaxHan}");
        sb.AppendLine($"Риити: {Riichi}, Ти: {Calls.GetValueOrDefault(MeldKind.Chi)}, Пон: {Calls.GetValueOrDefault(MeldKind.Pon)}, " +
                      $"відкритих Канів: {Calls.GetValueOrDefault(MeldKind.Kan)}, закритих: {ClosedKan}, з Пона: {AddedKan}");
        sb.AppendLine("Найчастіші яку: " + string.Join(", ", YakuCounts.OrderByDescending(p => p.Value).Take(topYaku).Select(p => $"{p.Key} {p.Value}")));
        sb.AppendLine($"Помилок: {Failures.Count}");
        foreach (var failure in Failures.Take(10))
        {
            sb.AppendLine("  - " + failure);
        }

        if (Failures.Count > 10)
        {
            sb.AppendLine($"  … і ще {Failures.Count - 10}");
        }

        return sb.ToString();
    }
}
