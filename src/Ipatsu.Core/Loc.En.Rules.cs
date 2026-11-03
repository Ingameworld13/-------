namespace Ipatsu.Core;

public static partial class Loc
{
    /// <summary>Англійський переклад службових рядків довідки правил (категорії яку, рядок вартості).</summary>
    private static readonly Dictionary<string, string> RulesEn = new()
    {
        ["1 хан"] = "1 han",
        ["2 хани"] = "2 han",
        ["3 хани і більше"] = "3+ han",
        ["Ятьюмани"] = "Yakuman",
        ["Ситуаційні (1–2 хани)"] = "Situational (1–2 han)",
        ["{0} хани"] = "{0} han",
        ["{0} ханів"] = "{0} han",
        ["Подвійний ятьюман (×{0})"] = "Double yakuman (×{0})",
        ["{0} (закрита рука)"] = "{0} (closed hand)",
        ["{0}; з відкритою рукою не діє"] = "{0}; not valid with an open hand",
        ["{0}, {1} (відкрита рука)"] = "{0}, {1} (open hand)",
    };
}