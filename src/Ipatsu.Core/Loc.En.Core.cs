namespace Ipatsu.Core;

public static partial class Loc
{
    /// <summary>Англійський переклад текстів Core: кістки, боти, результати, яку.</summary>
    private static readonly Dictionary<string, string> CoreEn = new()
    {
        // Кістки
        ["{0} медяк"] = "{0} Pin",
        ["{0} бамбук"] = "{0} Sou",
        ["{0} тьми"] = "{0} Man",
        ["Схід"] = "East",
        ["Південь"] = "South",
        ["Захід"] = "West",
        ["Північ"] = "North",
        ["Білий дракон"] = "White Dragon",
        ["Червоний дракон"] = "Red Dragon",
        ["Зелений дракон"] = "Green Dragon",

        // Гравці та боти
        ["Гравець"] = "Player",
        ["Бот {0}"] = "Bot {0}",
        ["Легкий"] = "Easy",
        ["Середній"] = "Normal",
        ["Важкий"] = "Hard",

        // Результати
        ["Манган"] = "Mangan",
        ["Ханеман"] = "Haneman",
        ["Байман"] = "Baiman",
        ["Санбайман"] = "Sanbaiman",
        ["Казое-ятьюман"] = "Kazoe yakuman",
        ["Ятьюман"] = "Yakuman",
        ["Нічия (кістки закінчились)"] = "Draw (wall exhausted)",
        ["Рон: {0} виграє на скиді гравця {1}"] = "Ron: {0} wins on {1}'s discard",
        ["Цумо: {0}"] = "Tsumo: {0}",
        ["ятьюман ×{0}"] = "yakuman ×{0}",
        ["ятьюман"] = "yakuman",
        ["{0} хан"] = "{0} han",
        ["{0}× ятьюман"] = "{0}× yakuman",
        ["{0} хан {1} фу"] = "{0} han {1} fu",
        ["Дора"] = "Dora",
        ["Ура-дора"] = "Ura-dora",
        ["Акадора (червоні п'ятірки)"] = "Aka dora (red fives)",
        ["Зіграно всі раунди"] = "All rounds played",
        ["У когось закінчились очки"] = "A player ran out of points",
        ["Партію завершено"] = "Match finished",

        // Яку: ятьюмани
        ["Дайсянген (великі три дракони)"] = "Daisangen (big three dragons)",
        ["Сууанко (чотири закриті трійки)"] = "Suuankou (four concealed triplets)",
        ["Сууканцу (чотири кани)"] = "Suukantsu (four kans)",
        ["Цуїсо (усі благородні)"] = "Tsuuiisou (all honors)",
        ["Рюїсо (усі зелені)"] = "Ryuuiisou (all green)",
        ["Чінроуто (лише термінали)"] = "Chinroutou (all terminals)",
        ["Дайсусі (великі чотири вітри)"] = "Daisuushii (big four winds)",
        ["Сьосусі (малі чотири вітри)"] = "Shousuushii (little four winds)",
        ["Чурен пото (дев'ять брам)"] = "Chuuren poutou (nine gates)",
        ["Тринадцять сиріт"] = "Kokushi musou (thirteen orphans)",
        ["Тенхо (небесна перемога)"] = "Tenhou (heavenly hand)",
        ["Чіхо (земна перемога)"] = "Chiihou (earthly hand)",

        // Яку: звичайні
        ["Пінфу"] = "Pinfu",
        ["Рянпейко (дві пари однакових послідовностей)"] = "Ryanpeikou (two pairs of identical sequences)",
        ["Іпейко (дві однакові послідовності)"] = "Iipeikou (two identical sequences)",
        ["Трійка драконів: {0}"] = "Dragon triplet: {0}",
        ["Вітер раунду: {0}"] = "Round wind: {0}",
        ["Вітер гравця: {0}"] = "Seat wind: {0}",
        ["Тільки прості"] = "Tanyao (all simples)",
        ["Тойтой (лише трійки)"] = "Toitoi (all triplets)",
        ["Саннанко (три закриті трійки)"] = "Sanankou (three concealed triplets)",
        ["Санканцу (три кани)"] = "Sankantsu (three kans)",
        ["Саншоку докоу (однакові трійки в трьох мастях)"] = "Sanshoku doukou (same triplet in three suits)",
        ["Саншоку дзюнь (однакові послідовності в трьох мастях)"] = "Sanshoku doujun (same sequence in three suits)",
        ["Ітцу (повний стрейт 1–9)"] = "Ittsu (full straight 1–9)",
        ["Сьосянген (малі три дракони)"] = "Shousangen (little three dragons)",
        ["Хонроуто (лише термінали й благородні)"] = "Honroutou (terminals and honors only)",
        ["Чанта (термінал чи благородна в кожному наборі)"] = "Chanta (terminal or honor in every set)",
        ["Джунчан (термінал у кожному наборі)"] = "Junchan (terminal in every set)",
        ["Хоніцу (одна масть і благородні)"] = "Honitsu (one suit plus honors)",
        ["Чиніцу (одна масть)"] = "Chinitsu (one suit)",
        ["Сім пар"] = "Chiitoitsu (seven pairs)",
        ["Дабл-риити"] = "Double riichi",
        ["Риити"] = "Riichi",
        ["Іпацу"] = "Ippatsu",
        ["Мен-цумо"] = "Menzen tsumo",
        ["Хайтей (цумо на останній кістці)"] = "Haitei (last-tile tsumo)",
        ["Хоутей (Рон на останньому скиді)"] = "Houtei (last-discard ron)",
        ["Ринсян (цумо після Кану)"] = "Rinshan (tsumo after kan)",
    };
}