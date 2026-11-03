namespace Ipatsu.Core;

/// <summary>Розділ внутрішньоігрових правил: заголовок і текст.</summary>
public sealed record RuleSection(string Title, string Body);

/// <summary>Особливий випадок, у якому наведено приклад руки (прапорці Риити, Іпацу тощо).</summary>
public enum ExampleSituation
{
    None,
    Riichi,
    Ippatsu,
    DoubleRiichi,
    Haitei,
    Houtei,
    Rinshan,
    Tenhou,
    Chiihou,
}

/// <summary>
/// Приклад виграшної руки для довідки. Записується у стандартному позначенні (<c>123m 11s E Wh</c>).
/// Злиття: <c>c:123p</c> (відкрите Ти), <c>p:555s</c> (відкритий Пон), <c>k:1111m</c> (відкритий Кан),
/// <c>K:1111m</c> (закритий Кан), через «;». Місце гравця — південь, вітер раунду — схід
/// (для Тенхо гравець — дилер на сході).
/// </summary>
/// <param name="Concealed">Приховані кістки разом з виграшною.</param>
/// <param name="Winning">Виграшна кістка (має бути серед прихованих).</param>
/// <param name="Melds">Злиття; порожньо для закритої руки.</param>
/// <param name="Tsumo">Перемога цумо (інакше Рон).</param>
/// <param name="Situation">Особливі умови.</param>
public sealed record ExampleHand(
    string Concealed,
    string Winning,
    string Melds = "",
    bool Tsumo = false,
    ExampleSituation Situation = ExampleSituation.None)
{
    public bool IsTsumo => Tsumo || Situation is ExampleSituation.Haitei or ExampleSituation.Rinshan
        or ExampleSituation.Tenhou or ExampleSituation.Chiihou;

    /// <summary>Усі кістки прикладу з унікальними копіями: спершу приховані, потім злиття.</summary>
    public (IReadOnlyList<Tile> Concealed, IReadOnlyList<Meld> Melds) Build()
    {
        var copies = new int[TileKind.Count];
        Tile Next(TileKind kind) => new(kind, copies[kind.Index]++);

        var concealed = TileKind.ParseMany(Concealed).Select(Next).ToList();
        var melds = new List<Meld>();

        foreach (var spec in Melds.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kinds = TileKind.ParseMany(spec[2..]);
            var tiles = kinds.Select(Next).ToList();
            var meld = spec[0] switch
            {
                'c' => new Meld(MeldKind.Chi, tiles, IsOpen: true),
                'p' => new Meld(MeldKind.Pon, tiles, IsOpen: true),
                'k' => new Meld(MeldKind.Kan, tiles, IsOpen: true),
                'K' => new Meld(MeldKind.Kan, tiles, IsOpen: false),
                _ => throw new FormatException($"Невідомий тип злиття: {spec}"),
            };
            var expected = meld.Kind == MeldKind.Kan ? 4 : 3;
            if (tiles.Count != expected)
            {
                throw new FormatException($"Злиття «{spec}» має {tiles.Count} кісток замість {expected}.");
            }

            melds.Add(meld);
        }

        return (concealed, melds);
    }

    public Tile WinningTile
    {
        get
        {
            var kind = TileKind.Parse(Winning);
            return Build().Concealed.Last(t => t.Kind == kind);
        }
    }

    /// <summary>Контекст для <see cref="ScoreCalculator.Evaluate"/>: так перевіряється, що приклад справді дає це яку.</summary>
    public WinContext ToContext()
    {
        var (concealed, melds) = Build();
        var kind = TileKind.Parse(Winning);
        return new WinContext
        {
            ConcealedTiles = concealed,
            Melds = melds,
            WinningTile = concealed.Last(t => t.Kind == kind),
            IsTsumo = IsTsumo,
            SeatWind = Situation == ExampleSituation.Tenhou ? TileKind.East : TileKind.South,
            RoundWind = TileKind.East,
            IsDealer = Situation == ExampleSituation.Tenhou,
            IsRiichi = Situation is ExampleSituation.Riichi or ExampleSituation.Ippatsu or ExampleSituation.DoubleRiichi,
            IsDoubleRiichi = Situation == ExampleSituation.DoubleRiichi,
            IsIppatsu = Situation == ExampleSituation.Ippatsu,
            IsHaitei = Situation == ExampleSituation.Haitei,
            IsHoutei = Situation == ExampleSituation.Houtei,
            IsRinshan = Situation == ExampleSituation.Rinshan,
            IsTenhou = Situation == ExampleSituation.Tenhou,
            IsChiihou = Situation == ExampleSituation.Chiihou,
        };
    }
}

/// <summary>Довідка про одну комбінацію (яку).</summary>
/// <param name="Key">Початок назви яку в <see cref="YakuEntry.Name"/> (за ним приклад звіряється з калькулятором).</param>
/// <param name="Title">Назва для показу.</param>
/// <param name="Category">Група у списку.</param>
/// <param name="Han">Хани із закритою рукою (для ятьюмана — 13 за кожен ятьюман).</param>
/// <param name="OpenHan">Хани з відкритою рукою; null — з відкритою рукою яку не діє.</param>
/// <param name="YakumanCount">Скільки ятьюманів дає (0 — звичайне яку).</param>
public sealed record YakuGuide(
    string Key,
    string Title,
    string Category,
    int Han,
    int? OpenHan,
    string Description,
    ExampleHand Example,
    int YakumanCount = 0)
{
    public bool IsYakuman => YakumanCount > 0;

    /// <summary>Рядок вартості для показу, наприклад «2 хани (закрита), 1 хан (відкрита)».</summary>
    public string CostText
    {
        get
        {
            if (IsYakuman)
            {
                return YakumanCount == 1 ? Loc.T("Ятьюман") : Loc.T("Подвійний ятьюман (×{0})", YakumanCount);
            }

            var closed = Loc.T("{0} (закрита рука)", HanText(Han));
            if (OpenHan is null)
            {
                return Loc.T("{0}; з відкритою рукою не діє", closed);
            }

            return OpenHan == Han ? HanText(Han) : Loc.T("{0}, {1} (відкрита рука)", closed, HanText(OpenHan.Value));
        }
    }

    private static string HanText(int han) => han switch
    {
        1 => Loc.T("1 хан"),
        >= 2 and <= 4 => Loc.T("{0} хани", han),
        _ => Loc.T("{0} ханів", han),
    };
}

/// <summary>Текст внутрішньоігрових правил і довідник яку з прикладами (українською).</summary>
public static partial class RulesContent
{
    public const string OneHan = "1 хан";
    public const string TwoHan = "2 хани";
    public const string ThreeHan = "3 хани і більше";
    public const string YakumanCategory = "Ятьюмани";
    public const string SituationalCategory = "Ситуаційні (1–2 хани)";

    private static readonly IReadOnlyList<string> CategoriesUk =
        new[] { OneHan, SituationalCategory, TwoHan, ThreeHan, YakumanCategory };

    private static readonly IReadOnlyList<RuleSection> SectionsUk = new RuleSection[]
    {
        new("Мета гри",
            "Чотири гравці (ви і троє ботів) намагаються першими зібрати комбінацію з 14 кісток. " +
            "Зазвичай це чотири набори по 3 кістки і одна пара. Вартість комбінації залежить від кісток, з яких вона складається " +
            "(див. розділ «Комбінації»).\n\n" +
            "Гравці ходять по черзі: беруть кістку зі стіни й скидають одну. Крім того, можна «красти» деякі кістки, скинуті суперниками."),

        new("Кістки",
            "Комплект складається зі 136 кісток: по 4 копії кожної з 34 різновидів.\n\n" +
            "• Три масті — медяки (p), бамбук (s) і тисячі (m) — зі значеннями від 1 до 9.\n" +
            "• Чотири вітри: східний, південний, західний, північний.\n" +
            "• Три дракони: білий, зелений, червоний.\n\n" +
            "Вітри й дракони називаються благородними. Кістки зі значенням 1 або 9 — термінали. " +
            "Кістки 2–8 — прості."),

        new("Ігрові зони",
            "Рука — кістки, з яких ви збираєте комбінацію.\n\n" +
            "Скид — ряд під ім'ям гравця. За скидами можна здогадатися, що в суперників на руках.\n\n" +
            "Злиття — набори з вкрадених кісток поряд із рукою. Розібрати їх уже не можна, і вони видимі всім.\n\n" +
            "Дилер — з нього починається кожен раунд, роль передається по колу. Перемога дилера дає більше очок, " +
            "а якщо дилер виграє за вашим скидом, ви теж платите більше. Гравець лишається дилером, доки в раунді не виграє хтось інший.\n\n" +
            "Дора — по центру лежать індикатори дори: спершу відкрита одна."),

        new("Набори",
            "Ти — три послідовні за значенням кістки однієї масті (наприклад 3-4-5 бамбуку).\n" +
            "Пон — три однакові кістки.\n" +
            "Кан — чотири однакові кістки.\n" +
            "Пара — дві однакові кістки.\n\n" +
            "Щоб виграти, потрібні 4 набори (Ти, Пон або Кан) і пара. Є й інші виграшні руки: Сім пар і Тринадцять сиріт."),

        new("Злиття (крадіжка кісток)",
            "Одразу після скиду суперника ви можете забрати його кістку й викласти набір у зону злиття.\n\n" +
            "Ти — кістка добудовує послідовність. Красти можна тільки в гравця ліворуч від вас.\n" +
            "Пон — скинута кістка збігається з парою з вашої руки.\n" +
            "Кан — у вас є трійка, а суперник скинув четверту таку саму кістку.\n\n" +
            "Якщо у вас є відкритий Пон і ви берете четверту таку кістку зі стіни, можна об'явити Кан, перетворивши Пон на Кан.\n\n" +
            "Рука без відкритих злиттів вважається закритою. Одні яку діють лише із закритою рукою, інші втрачають частину вартості, " +
            "якщо рука відкрита, тому красти без потреби не варто. Кожен оголошений Кан відкриває нову дору."),

        new("Закритий Кан і Риити",
            "Закритий Кан — якщо ви зібрали 4 однакові кістки в руці, їх можна викласти як закритий Кан: рука при цьому лишається закритою.\n\n" +
            "Риити — якщо рука закрита й для перемоги бракує однієї кістки, ви можете оголосити Риити, заплативши 1000 очок (ставка залишається на столі " +
            "й дістається переможцю раунду). Після цього ви не можете змінювати руку: скидаєте кожну кістку, що прийшла, крім виграшної. " +
            "Натомість Риити додає хан, а ура-дора (кістки під індикаторами) теж починає приносити очки.\n\n" +
            "Риити неможливе, якщо всі кістки, що потрібні для перемоги, вже вичерпані (їх більше немає в грі). " +
            "У режимі Риити клікніть кістку, яку хочете скинути: гра покаже, чого вам бракуватиме для перемоги."),

        new("Дора",
            "У кожному раунді є індикатор дори. Дорою є кістка, наступна за індикатором. Кожна кістка дори у вашій комбінації додає 1 хан " +
            "(але не дає яку: без яку виграти не можна).\n\n" +
            "Порядок: 1 > 2 > 3 > 4 > 5 > 6 > 7 > 8 > 9 > 1.\n" +
            "Вітри: схід > південь > захід > північ > схід.\n" +
            "Дракони: білий > червоний > зелений > білий.\n\n" +
            "Нову дору відкриває кожен Кан. Якщо ви виграли з Риити, ураховується і ура-дора. " +
            "Якщо в налаштуваннях увімкнено червоні п'ятірки, кожна червона п'ятірка в руці теж додає 1 хан."),

        new("Перемога: Рон і Цумо",
            "Рон — вам бракує однієї кістки, і її щойно скинув інший гравець: оголосіть Рон. Платить гравець, який скинув кістку.\n\n" +
            "Цумо — ви взяли зі стіни кістку, що завершує комбінацію: оголосіть Цумо. Платять усі троє суперників.\n\n" +
            "Якщо Рон оголосили кілька гравців одночасно, перемагає один із них (ваш Рон має пріоритет над ботами). " +
            "Якщо ви й бот претендуєте на один скид, у вас є 3 секунди, щоб натиснути Рон."),

        new("Додаткові правила",
            "• Щоб оголосити Рон або Цумо, у руці має бути щонайменше одне яку. Зібрати чотири набори й пару ще не означає виграти.\n" +
            "• Якщо ви могли оголосити Рон, але пропустили, ви не можете виграти Рон за жодним скидом до свого наступного ходу " +
            "(після Риити — до кінця раунду). Цумо при цьому доступне.\n" +
            "• Рон не забороняється, якщо виграшну кістку ви скидали раніше в цьому раунді.\n" +
            "• Куітан: «Тільки прості» діє й з відкритою рукою — це перемикач у налаштуваннях."),

        new("Підрахунок очок",
            "Вартість руки залежить від ханів (яку, дора, ура-дора, червоні п'ятірки) і фу. Фу починаються з 20 і збільшуються за закритий Рон, цумо, " +
            "трійки й кани (закриті та з терміналів і благородних — більше), пару-яку й незручне очікування. Сім пар завжди дає 25 фу.\n\n" +
            "Базові очки = фу × 2^(хани + 2), але не більше ліміту:\n" +
            "• Манган — 5 ханів (або базові очки від 2000): 2000.\n" +
            "• Ханеман — 6–7 ханів: 3000.\n" +
            "• Баїман — 8–10 ханів: 4000.\n" +
            "• Санбаїман — 11–12 ханів: 6000.\n" +
            "• Казое-ятьюман — 13 і більше ханів: 8000.\n" +
            "• Ятьюман — комбінація-ятьюман: 8000 за кожен ятьюман.\n\n" +
            "Рон: платить той, хто скинув кістку, базові очки ×4 (×6, якщо переможець — дилер). " +
            "Цумо: дилер платить ×2, кожен інший ×1 (якщо переможець — дилер, усі платять ×2). Усі суми округлюються вгору до 100.\n\n" +
            "Нічия (стіна закінчилась): гравці, що чекають на кістку (тенпай), отримують разом 3000 від тих, хто не чекає. " +
            "Ставки Риити в такому раунді пропадають."),

        new("Поради новачкам",
            "Тільки прості — тримайте в руці лише кістки 2–8, без терміналів і благородних. З куітаном можна вільно красти скиди, " +
            "тож це один із найлегших способів виграти.\n\n" +
            "Трійка драконів, вітер гравця або вітер раунду — будь-яка рука, у якій є така трійка, вже має яку.\n\n" +
            "Не крадіть без потреби: закрита рука дозволяє оголосити Риити й дає більше ханів."),

        new("Керування",
            "Клікніть кістку, щоб підняти її, і клікніть ще раз (або двічі швидко), щоб скинути.\n\n" +
            "Пробіл — Пас. Enter — Цумо або Рон. Esc — скасувати вибір. F1 — це вікно правил.\n\n" +
            "На столі підсвічена остання скинута кістка, а кістка, якою оголошено Риити, виділена окремо."),
    };

    private static readonly IReadOnlyList<YakuGuide> YakuUk = new YakuGuide[]
    {
        // ----- 1 хан -----
        new("Пінфу", "Пінфу", OneHan, 1, null,
            "Закрита рука з чотирьох послідовностей і пари, що не є яку-кісткою (не дракон, не ваш вітер, не вітер раунду). Очікування — двостороннє.",
            new ExampleHand("123m 456m 789p 234s 55p", "4s")),
        new("Іпейко", "Іпейко (дві однакові послідовності)", OneHan, 1, null,
            "Закрита рука, у якій є дві однакові послідовності однієї масті.",
            new ExampleHand("112233m 456p 789p 55s", "5s")),
        new("Тільки прості", "Тільки прості", OneHan, 1, 1,
            "У руці лише кістки від 2 до 8: жодних терміналів і благородних. З відкритою рукою діє, якщо ввімкнено куітан.",
            new ExampleHand("234m 345p 678p 456s 55s", "5s")),
        new("Трійка драконів", "Трійка драконів", OneHan, 1, 1,
            "Пон або Кан із білих, зелених або червоних драконів. Кожна така трійка дає 1 хан.",
            new ExampleHand("Rd Rd Rd 123m 456m 789p 55s", "5s")),
        new("Вітер раунду", "Вітер раунду", OneHan, 1, 1,
            "Пон або Кан із кісток вітру поточного раунду (у таких партіях це схід).",
            new ExampleHand("E E E 123m 456m 789p 55s", "5s")),
        new("Вітер гравця", "Вітер гравця", OneHan, 1, 1,
            "Пон або Кан із кісток вашого вітру (місця за столом). У прикладі гравець сидить на півдні.",
            new ExampleHand("S S S 123m 456m 789p 55s", "5s")),

        // ----- ситуаційні -----
        new("Риити", "Риити", SituationalCategory, 1, null,
            "Закрита рука, що чекає на одну кістку, і ви оголосили Риити.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.Riichi)),
        new("Іпацу", "Іпацу", SituationalCategory, 1, null,
            "Ви виграли протягом одного кола після оголошення Риити, поки ніхто не зробив злиття чи Кан.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.Ippatsu)),
        new("Мен-цумо", "Мен-цумо", SituationalCategory, 1, null,
            "Перемога цумо із закритою рукою.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Tsumo: true)),
        new("Хайтей", "Хайтей (цумо на останній кістці)", SituationalCategory, 1, 1,
            "Цумо на останній кістці, взятій зі стіни.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.Haitei)),
        new("Хоутей", "Хоутей (Рон на останньому скиді)", SituationalCategory, 1, 1,
            "Рон на кістці, яка стала останнім скидом раунду.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.Houtei)),
        new("Ринсян", "Ринсян (цумо після Кану)", SituationalCategory, 1, 1,
            "Цумо на додатковій кістці, яку ви взяли після оголошення Кану.",
            new ExampleHand("123m 456m 789p 11s", "1s", "K:5555s", Situation: ExampleSituation.Rinshan)),
        new("Дабл-риити", "Дабл-риити", SituationalCategory, 2, null,
            "Риити, оголошене на першому ході, до будь-яких злиттів. Дає 2 хани замість 1.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.DoubleRiichi)),

        // ----- 2 хани -----
        new("Сім пар", "Сім пар", TwoHan, 2, null,
            "Закрита рука із сімох різних пар. Завжди 25 фу.",
            new ExampleHand("11m 33m 55p 77p 99s 22s E E", "E")),
        new("Тойтой", "Тойтой (лише трійки)", TwoHan, 2, 2,
            "Усі чотири набори — Пони або Кани, без послідовностей.",
            new ExampleHand("111m 333p 22m", "2m", "p:555s;p:Rd Rd Rd")),
        new("Саннанко", "Саннанко (три закриті трійки)", TwoHan, 2, 2,
            "Три закриті трійки (Пони або Кани, зібрані без чужих кісток).",
            new ExampleHand("111m 222p 333s 456m 55s", "5s")),
        new("Санканцу", "Санканцу (три кани)", TwoHan, 2, 2,
            "Три Кани в одній руці.",
            new ExampleHand("456m 55s", "5s", "K:1111m;K:2222p;K:3333s")),
        new("Саншоку докоу", "Саншоку докоу (однакові трійки в трьох мастях)", TwoHan, 2, 2,
            "Три однакові за значенням трійки в трьох різних мастях.",
            new ExampleHand("222m 222p 222s 456m 77s", "7s")),
        new("Саншоку дзюнь", "Саншоку дзюнь (однакові послідовності в трьох мастях)", TwoHan, 2, 1,
            "Однакова послідовність у всіх трьох мастях.",
            new ExampleHand("123m 123p 123s 456m 77s", "7s")),
        new("Ітцу", "Ітцу (повний стрейт 1–9)", TwoHan, 2, 1,
            "Три послідовності 1-2-3, 4-5-6 і 7-8-9 в одній масті.",
            new ExampleHand("123m 456m 789m 234p 55s", "5s")),
        new("Чанта", "Чанта (термінал чи благородна в кожному наборі)", TwoHan, 2, 1,
            "У кожному наборі і в парі є термінал або благородна кістка; є принаймні одна послідовність і хоча б одна благородна.",
            new ExampleHand("123m 789m 123p 999p E E", "E")),
        new("Хонроуто", "Хонроуто (лише термінали й благородні)", TwoHan, 2, 2,
            "Усі кістки — термінали або благородні. Звичайно йде з Тойтой.",
            new ExampleHand("111m 999m E E", "E", "p:111p;p:Rd Rd Rd")),
        new("Сьосянген", "Сьосянген (малі три дракони)", TwoHan, 2, 2,
            "Два набори драконів і пара з третього дракона. Додатково дають яку за кожну трійку драконів.",
            new ExampleHand("Rd Rd Rd Gr Gr Gr Wh Wh 123m 456p", "Wh")),

        // ----- 3+ ханів -----
        new("Рянпейко", "Рянпейко (дві пари однакових послідовностей)", ThreeHan, 3, null,
            "Закрита рука, у якій двічі є Іпейко.",
            new ExampleHand("112233m 112233p 55s", "5s")),
        new("Джунчан", "Джунчан (термінал у кожному наборі)", ThreeHan, 3, 2,
            "У кожному наборі й у парі є термінал (1 або 9), благородних немає.",
            new ExampleHand("123m 789m 123p 789p 11s", "1s")),
        new("Хоніцу", "Хоніцу (одна масть і благородні)", ThreeHan, 3, 2,
            "Кістки лише однієї масті та благородні.",
            new ExampleHand("123m 234m 567m Rd Rd Rd 99m", "9m")),
        new("Чиніцу", "Чиніцу (одна масть)", ThreeHan, 6, 5,
            "Усі кістки однієї масті, без благородних.",
            new ExampleHand("123m 234m 567m 789m 55m", "5m")),

        // ----- ятьюмани -----
        new("Тринадцять сиріт", "Тринадцять сиріт", YakumanCategory, 13, null,
            "Усі 13 терміналів і благородних кісток по одній і ще одна копія будь-якої з них.",
            new ExampleHand("1m 9m 1p 9p 1s 9s E S W N Wh Rd Gr Gr", "Gr"), YakumanCount: 1),
        new("Сууанко", "Сууанко (чотири закриті трійки)", YakumanCategory, 13, null,
            "Чотири закриті трійки й пара.",
            new ExampleHand("111m 222p 333s E E E 55p", "5p"), YakumanCount: 1),
        new("Дайсянген", "Дайсянген (великі три дракони)", YakumanCategory, 13, 13,
            "Трійки з усіх трьох драконів.",
            new ExampleHand("Wh Wh Wh Rd Rd Rd Gr Gr Gr 123m 55p", "5p"), YakumanCount: 1),
        new("Цуїсо", "Цуїсо (усі благородні)", YakumanCategory, 13, 13,
            "Рука складається лише з вітрів і драконів.",
            new ExampleHand("E E E S S S Wh Wh Wh Rd Rd Rd Gr Gr", "Gr"), YakumanCount: 1),
        new("Рюїсо", "Рюїсо (усі зелені)", YakumanCategory, 13, 13,
            "Лише зелені кістки: бамбук 2, 3, 4, 6, 8 і зелений дракон.",
            new ExampleHand("234s 234s 66s 888s Gr Gr Gr", "6s"), YakumanCount: 1),
        new("Чінроуто", "Чінроуто (лише термінали)", YakumanCategory, 13, 13,
            "Усі кістки — термінали (1 і 9).",
            new ExampleHand("111m 999m 111p 999p 11s", "1s"), YakumanCount: 1),
        new("Сууканцу", "Сууканцу (чотири кани)", YakumanCategory, 13, 13,
            "Чотири Кани й пара.",
            new ExampleHand("55s", "5s", "K:1111m;K:2222p;K:3333s;K:9999m"), YakumanCount: 1),
        new("Сьосусі", "Сьосусі (малі чотири вітри)", YakumanCategory, 13, 13,
            "Три набори вітрів і пара з четвертого вітру.",
            new ExampleHand("E E E S S S W W W N N 123m", "1m"), YakumanCount: 1),
        new("Дайсусі", "Дайсусі (великі чотири вітри)", YakumanCategory, 26, 26,
            "Чотири набори вітрів. Рахується як подвійний ятьюман.",
            new ExampleHand("E E E S S S W W W N N N 55p", "5p"), YakumanCount: 2),
        new("Чурен пото", "Чурен пото (дев'ять брам)", YakumanCategory, 13, null,
            "Закрита рука однієї масті: 1-1-1-2-3-4-5-6-7-8-9-9-9 плюс будь-яка кістка тієї самої масті.",
            new ExampleHand("1m 1m 1m 2m 3m 4m 5m 5m 6m 7m 8m 9m 9m 9m", "5m"), YakumanCount: 1),
        new("Тенхо", "Тенхо (небесна перемога)", YakumanCategory, 13, null,
            "Дилер виграє цумо на початковій руці.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.Tenhou), YakumanCount: 1),
        new("Чіхо", "Чіхо (земна перемога)", YakumanCategory, 13, null,
            "Недилер виграє цумо на першому доборі, до будь-яких злиттів.",
            new ExampleHand("123m 456m 789p 234s 55s", "5s", Situation: ExampleSituation.Chiihou), YakumanCount: 1),
    };
}
