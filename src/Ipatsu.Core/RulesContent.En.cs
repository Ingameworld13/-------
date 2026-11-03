namespace Ipatsu.Core;

/// <summary>
/// Англійська версія довідки з правил. Розділи йдуть у тому самому порядку, що й в українській;
/// яку зіставляються за <see cref="YakuGuide.Key"/> (ключі лишаються українськими, як і приклади рук).
/// </summary>
public static partial class RulesContent
{
    private static readonly Lazy<IReadOnlyList<RuleSection>> SectionsEnLazy = new(() => new RuleSection[]
    {
        new("Goal of the game",
            "Four players (you and three bots) race to be the first to build a winning hand of 14 tiles. " +
            "Usually that is four sets of 3 tiles and one pair. The value of the hand depends on the tiles it consists of " +
            "(see the “Yaku (hand combinations)” section).\n\n" +
            "Players take turns: draw a tile from the wall and discard one. You can also “steal” certain tiles discarded by opponents."),

        new("Tiles",
            "The set has 136 tiles: 4 copies of each of 34 kinds.\n\n" +
            "• Three suits — Pin (circles, p), Sou (bamboo, s) and Man (characters, m) — numbered 1 to 9.\n" +
            "• Four winds: East, South, West, North.\n" +
            "• Three dragons: White, Green, Red.\n\n" +
            "Winds and dragons are called honors. Tiles numbered 1 or 9 are terminals. " +
            "Tiles 2–8 are simples."),

        new("Play areas",
            "Hand — the tiles you build your combination from.\n\n" +
            "Discards — the row under each player's name. Discards give clues about what the opponents are holding.\n\n" +
            "Melds — sets made of stolen tiles, placed beside the hand. They can no longer be broken up and are visible to everyone.\n\n" +
            "Dealer — every round starts with the dealer, and the role passes around the table. A dealer win pays more, " +
            "and if the dealer wins off your discard you pay more too. A player stays dealer until someone else wins a round.\n\n" +
            "Dora — the dora indicators lie in the center: at first only one is revealed."),

        new("Sets",
            "Chi — three consecutive tiles of one suit (for example 3-4-5 Sou).\n" +
            "Pon — three identical tiles.\n" +
            "Kan — four identical tiles.\n" +
            "Pair — two identical tiles.\n\n" +
            "To win you need 4 sets (Chi, Pon or Kan) and a pair. There are other winning hands too: Seven Pairs and Thirteen Orphans."),

        new("Melds (stealing tiles)",
            "Right after an opponent's discard you may take that tile and lay out a set in the meld area.\n\n" +
            "Chi — the tile completes a sequence. You can only steal from the player to your left.\n" +
            "Pon — the discarded tile matches a pair in your hand.\n" +
            "Kan — you hold a triplet and an opponent discards the fourth identical tile.\n\n" +
            "If you have an open Pon and draw the fourth identical tile from the wall, you can declare Kan, turning the Pon into a Kan.\n\n" +
            "A hand without open melds is called closed. Some yaku work only with a closed hand, others lose some of their value " +
            "if the hand is open, so don't steal without a reason. Every declared Kan reveals a new dora."),

        new("Closed kan and riichi",
            "Closed Kan — if you gather 4 identical tiles in your hand you can lay them out as a closed Kan; the hand stays closed.\n\n" +
            "Riichi — if your hand is closed and one tile away from winning, you can declare Riichi by paying 1000 points (the stake stays on the table " +
            "and goes to the winner of the round). After that you cannot change your hand: you discard every tile you draw, except a winning one. " +
            "In return Riichi adds a han, and ura-dora (the tiles under the indicators) start to score too.\n\n" +
            "Riichi is impossible if all the tiles you would need to win are already used up (none remain in play). " +
            "In Riichi mode, click the tile you want to discard: the game shows what you would still need to win."),

        new("Dora",
            "Every round has a dora indicator. The dora is the tile that follows the indicator. Each dora tile in your hand adds 1 han " +
            "(but it is not a yaku: you cannot win without a yaku).\n\n" +
            "Order: 1 > 2 > 3 > 4 > 5 > 6 > 7 > 8 > 9 > 1.\n" +
            "Winds: East > South > West > North > East.\n" +
            "Dragons: White > Red > Green > White.\n\n" +
            "Every Kan reveals a new dora. If you won after declaring Riichi, ura-dora counts as well. " +
            "If red fives are enabled in the settings, each red five in your hand also adds 1 han."),

        new("Winning: Ron and Tsumo",
            "Ron — you need one tile and another player has just discarded it: declare Ron. The player who discarded the tile pays.\n\n" +
            "Tsumo — you draw the tile that completes your hand from the wall: declare Tsumo. All three opponents pay.\n\n" +
            "If several players declare Ron at once, one of them wins (your Ron has priority over the bots). " +
            "If you and a bot claim the same discard, you have 3 seconds to press Ron."),

        new("Additional rules",
            "• To declare Ron or Tsumo your hand must contain at least one yaku. Four sets and a pair alone do not win.\n" +
            "• If you could have declared Ron but passed, you cannot win by Ron on any discard until your next turn " +
            "(after Riichi — until the end of the round). Tsumo remains available.\n" +
            "• Ron is not forbidden if you discarded the winning tile earlier in this round.\n" +
            "• Kuitan: Tanyao (“All simples”) also works with an open hand — this is a switch in the settings."),

        new("Scoring",
            "A hand's value depends on han (yaku, dora, ura-dora, red fives) and fu. Fu start at 20 and increase for a closed Ron, tsumo, " +
            "triplets and kans (concealed ones, and ones of terminals and honors, count more), a yaku pair and an awkward wait. Seven Pairs always gives 25 fu.\n\n" +
            "Base points = fu × 2^(han + 2), capped by the limit:\n" +
            "• Mangan — 5 han (or base points of 2000 and more): 2000.\n" +
            "• Haneman — 6–7 han: 3000.\n" +
            "• Baiman — 8–10 han: 4000.\n" +
            "• Sanbaiman — 11–12 han: 6000.\n" +
            "• Kazoe yakuman — 13 or more han: 8000.\n" +
            "• Yakuman — a yakuman hand: 8000 per yakuman.\n\n" +
            "Ron: the player who discarded the tile pays the base points ×4 (×6 if the winner is the dealer). " +
            "Tsumo: the dealer pays ×2, each other player ×1 (if the winner is the dealer, everyone pays ×2). All amounts are rounded up to 100.\n\n" +
            "Draw (the wall runs out): players who are waiting for a tile (tenpai) receive 3000 in total from those who are not. " +
            "Riichi stakes in such a round are lost."),

        new("Tips for beginners",
            "Tanyao (all simples) — keep only tiles 2–8 in your hand, with no terminals or honors. With kuitan you can steal discards freely, " +
            "so this is one of the easiest ways to win.\n\n" +
            "Dragon triplet, seat wind or round wind — any hand that contains such a triplet already has a yaku.\n\n" +
            "Don't steal without a need: a closed hand lets you declare Riichi and gives more han."),

        new("Controls",
            "Click a tile to raise it, and click again (or double-click quickly) to discard it.\n\n" +
            "Space — Pass. Enter — Tsumo or Ron. Esc — cancel the selection. F1 — this rules window.\n\n" +
            "The last discarded tile is highlighted on the table, and the tile that declared Riichi is shown separately."),
    });

    private static readonly Lazy<IReadOnlyList<YakuGuide>> YakuEnLazy = new(BuildYakuEn);

    private static readonly Lazy<IReadOnlyList<string>> CategoriesEnLazy =
        new(() => CategoriesUk.Select(c => Loc.Translate(c, Language.English)).ToList());

    /// <summary>Англійські назви та описи яку за українським ключем.</summary>
    private static readonly Dictionary<string, (string Title, string Description)> YakuTextEn = new()
    {
        ["Пінфу"] = ("Pinfu",
            "A closed hand of four sequences and a pair that is not a yaku tile (not a dragon, not your wind, not the round wind). The wait must be two-sided."),
        ["Іпейко"] = ("Iipeikou (two identical sequences)",
            "A closed hand that contains two identical sequences of the same suit."),
        ["Тільки прості"] = ("Tanyao (all simples)",
            "The hand contains only tiles 2 through 8: no terminals and no honors. Works with an open hand if kuitan is enabled."),
        ["Трійка драконів"] = ("Dragon triplet",
            "A pon or kan of white, green or red dragons. Each such triplet gives 1 han."),
        ["Вітер раунду"] = ("Round wind",
            "A pon or kan of the current round's wind (East in these matches)."),
        ["Вітер гравця"] = ("Seat wind",
            "A pon or kan of your own seat wind. In the example the player sits South."),
        ["Риити"] = ("Riichi",
            "A closed hand waiting for one tile, and you declared Riichi."),
        ["Іпацу"] = ("Ippatsu",
            "You won within one go-around after declaring Riichi, before anyone made a call or a kan."),
        ["Мен-цумо"] = ("Menzen tsumo",
            "A tsumo win with a closed hand."),
        ["Хайтей"] = ("Haitei (last-tile tsumo)",
            "Tsumo on the very last tile drawn from the wall."),
        ["Хоутей"] = ("Houtei (last-discard ron)",
            "Ron on the tile that is the last discard of the round."),
        ["Ринсян"] = ("Rinshan (tsumo after kan)",
            "Tsumo on the replacement tile you drew after declaring a kan."),
        ["Дабл-риити"] = ("Double riichi",
            "Riichi declared on your first turn, before any calls. Gives 2 han instead of 1."),
        ["Сім пар"] = ("Chiitoitsu (seven pairs)",
            "A closed hand of seven different pairs. Always 25 fu."),
        ["Тойтой"] = ("Toitoi (all triplets)",
            "All four sets are pons or kans, with no sequences."),
        ["Саннанко"] = ("Sanankou (three concealed triplets)",
            "Three concealed triplets (pons or kans formed without stolen tiles)."),
        ["Санканцу"] = ("Sankantsu (three kans)",
            "Three kans in one hand."),
        ["Саншоку докоу"] = ("Sanshoku doukou (same triplet in three suits)",
            "Three triplets of the same number in three different suits."),
        ["Саншоку дзюнь"] = ("Sanshoku doujun (same sequence in three suits)",
            "The same sequence in all three suits."),
        ["Ітцу"] = ("Ittsu (full straight 1–9)",
            "The three sequences 1-2-3, 4-5-6 and 7-8-9 in one suit."),
        ["Чанта"] = ("Chanta (terminal or honor in every set)",
            "Every set and the pair contains a terminal or an honor; there is at least one sequence and at least one honor."),
        ["Хонроуто"] = ("Honroutou (terminals and honors only)",
            "All tiles are terminals or honors. Usually goes together with Toitoi."),
        ["Сьосянген"] = ("Shousangen (little three dragons)",
            "Two dragon sets and a pair of the third dragon. Also scores a yaku for each dragon triplet."),
        ["Рянпейко"] = ("Ryanpeikou (two pairs of identical sequences)",
            "A closed hand that contains Iipeikou twice."),
        ["Джунчан"] = ("Junchan (terminal in every set)",
            "Every set and the pair contains a terminal (1 or 9); there are no honors."),
        ["Хоніцу"] = ("Honitsu (one suit plus honors)",
            "Tiles of only one suit plus honors."),
        ["Чиніцу"] = ("Chinitsu (one suit)",
            "All tiles are of one suit, with no honors."),
        ["Тринадцять сиріт"] = ("Kokushi musou (thirteen orphans)",
            "All 13 kinds of terminals and honors once each, plus one more copy of any of them."),
        ["Сууанко"] = ("Suuankou (four concealed triplets)",
            "Four concealed triplets and a pair."),
        ["Дайсянген"] = ("Daisangen (big three dragons)",
            "Triplets of all three dragons."),
        ["Цуїсо"] = ("Tsuuiisou (all honors)",
            "The hand consists only of winds and dragons."),
        ["Рюїсо"] = ("Ryuuiisou (all green)",
            "Only green tiles: Sou 2, 3, 4, 6, 8 and the green dragon."),
        ["Чінроуто"] = ("Chinroutou (all terminals)",
            "All tiles are terminals (1 and 9)."),
        ["Сууканцу"] = ("Suukantsu (four kans)",
            "Four kans and a pair."),
        ["Сьосусі"] = ("Shousuushii (little four winds)",
            "Three sets of winds and a pair of the fourth wind."),
        ["Дайсусі"] = ("Daisuushii (big four winds)",
            "Four sets of winds. Counts as a double yakuman."),
        ["Чурен пото"] = ("Chuuren poutou (nine gates)",
            "A closed single-suit hand: 1-1-1-2-3-4-5-6-7-8-9-9-9 plus any tile of the same suit."),
        ["Тенхо"] = ("Tenhou (heavenly hand)",
            "The dealer wins by tsumo on the starting hand."),
        ["Чіхо"] = ("Chiihou (earthly hand)",
            "A non-dealer wins by tsumo on the first draw, before any calls."),
    };

    private static IReadOnlyList<YakuGuide> BuildYakuEn() => YakuUk
        .Select(g =>
        {
            var (title, description) = YakuTextEn[g.Key];
            return g with
            {
                Title = title,
                Description = description,
                Category = Loc.Translate(g.Category, Language.English),
            };
        })
        .ToList();

    /// <summary>Розділи правил поточною мовою інтерфейсу.</summary>
    public static IReadOnlyList<RuleSection> Sections => SectionsIn(Loc.Current);

    /// <summary>Довідник яку поточною мовою інтерфейсу.</summary>
    public static IReadOnlyList<YakuGuide> Yaku => YakuIn(Loc.Current);

    /// <summary>Категорії яку поточною мовою (порядок збігається з <see cref="YakuGuide.Category"/>).</summary>
    public static IReadOnlyList<string> Categories => CategoriesIn(Loc.Current);

    public static IReadOnlyList<RuleSection> SectionsIn(Language language) =>
        language == Language.English ? SectionsEnLazy.Value : SectionsUk;

    public static IReadOnlyList<YakuGuide> YakuIn(Language language) =>
        language == Language.English ? YakuEnLazy.Value : YakuUk;

    public static IReadOnlyList<string> CategoriesIn(Language language) =>
        language == Language.English ? CategoriesEnLazy.Value : CategoriesUk;
}