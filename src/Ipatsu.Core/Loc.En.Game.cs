namespace Ipatsu.Core;

public static partial class Loc
{
    /// <summary>Англійський переклад текстів застосунку (меню, налаштування, стіл, діалоги, вікно правил).</summary>
    private static readonly Dictionary<string, string> GameEn = new()
    {
        // Головне меню
        ["Іпацу — маджонг"] = "Ipatsu — Mahjong",
        ["ІПАЦУ"] = "IPATSU",
        ["Нова гра"] = "New game",
        ["Налаштування"] = "Settings",
        ["Правила"] = "Rules",
        ["Вихід"] = "Exit",
        ["Не вдалося зберегти налаштування: {0}"] = "Could not save settings: {0}",

        // Налаштування
        ["Мова"] = "Language",
        ["Режим гри"] = "Game mode",
        ["Тонсен (4 раунди)"] = "Tonsen (4 rounds)",
        ["Ханчан (8 раундів)"] = "Hanchan (8 rounds)",
        ["Куітан (прості з відкритою рукою)"] = "Kuitan (tanyao with an open hand)",
        ["Складність ботів"] = "Bot difficulty",
        ["Пауза між діями ботів"] = "Delay between bot actions",
        ["Гучність"] = "Volume",
        ["Анімації"] = "Animations",
        ["миттєво"] = "instant",
        ["{0} мс"] = "{0} ms",
        ["Зберегти"] = "Save",
        ["Скасувати"] = "Cancel",

        // Стіл
        ["Іпацу — стіл"] = "Ipatsu — table",
        ["Цумо"] = "Tsumo",
        ["Рон"] = "Ron",
        ["Кан"] = "Kan",
        ["Пон"] = "Pon",
        ["Ти"] = "Chi",
        ["Пас"] = "Pass",
        ["Наступний раунд"] = "Next round",
        ["У меню"] = "Menu",
        ["Правила (F1)"] = "Rules (F1)",
        ["Закритий Кан {0}"] = "Closed kan {0}",
        ["Кан з Пона {0}"] = "Kan from pon {0}",
        ["Ти: {0} + {1}"] = "Chi: {0} + {1}",
        ["Дію відхилено: {0}"] = "Action rejected: {0}",
        ["Вітер: {0}   Стіна: {1}"] = "Wind: {0}   Wall: {1}",
        ["Ставки Риити: {0}"] = "Riichi sticks: {0}",
        ["Дилер: {0}"] = "Dealer: {0}",
        ["Раунд завершено"] = "Round finished",
        ["Хід: {0}"] = "Turn: {0}",
        ["(дилер)"] = "(dealer)",
        ["РИИТИ"] = "RIICHI",
        ["Для перемоги потрібно (ще клік — скинути з Риити):"] = "Needed to win (click again to discard with riichi):",
        ["Конфлікт Рон: {0:0.0} с"] = "Ron conflict: {0:0.0} s",
        ["Риити: оберіть кістку (підсвічені) — перший клік показує, що потрібно для перемоги, другий клік скидає."] =
            "Riichi: choose a highlighted tile — the first click shows what you need to win, the second discards.",
        ["Ваш хід: клікніть кістку, щоб підняти, і ще раз — щоб скинути."] =
            "Your turn: click a tile to raise it, click again to discard.",
        ["Реакція на скид: Рон конфліктує з ботом, лишилось {0:0.0} с."] =
            "Reaction: your Ron conflicts with a bot, {0:0.0} s left.",
        ["Реакція на скид: оберіть дію або Пас (Пробіл)."] = "Reaction: choose an action or Pass (Space).",
        ["Раунд завершено."] = "Round finished.",
        ["Партію завершено: {0}."] = "Match finished: {0}.",
        ["Ходять боти…"] = "Bots are playing…",

        // Результати раунду та партії
        ["Результат раунду"] = "Round result",
        ["Далі"] = "Next",
        ["Індикатори дори"] = "Dora indicators",
        ["Індикатори ура-дори"] = "Ura-dora indicators",
        ["Яку"] = "Yaku",
        ["Хани"] = "Han",
        ["Було"] = "Before",
        ["Зміна"] = "Change",
        ["Стало"] = "After",
        ["Підсумки партії"] = "Match summary",
        ["Місце"] = "Place",
        ["Очки"] = "Points",
        ["До столу"] = "Back to table",

        // Вікно правил (каркас; самі тексти правил — у Loc.En.Rules.cs)
        ["Правила гри"] = "Game rules",
        ["ПРАВИЛА ГРИ"] = "GAME RULES",
        ["КОМБІНАЦІЇ (ЯКУ)"] = "YAKU (HAND COMBINATIONS)",
        ["Вартість: {0}"] = "Value: {0}",
        ["цумо"] = "tsumo",
        ["Виграшна кістка виділена золотом. У закритому Кані крайні кістки лежать сорочкою вгору."] =
            "The winning tile is highlighted in gold. In a closed kan the outer tiles lie face down.",
        ["Приклад виграшної руки ({0}{1}):"] = "Winning hand example ({0}{1}):",
        [", Риити оголошено"] = ", riichi declared",
        [", Риити оголошено, виграш у перше коло"] = ", riichi declared, won within the first go-around",
        [", Риити на першому ході"] = ", riichi on the first turn",
        [", остання кістка стіни"] = ", last tile of the wall",
        [", останній скид раунду"] = ", last discard of the round",
        [", кістка після Кану"] = ", tile drawn after a kan",
        [", ви дилер, початкова рука"] = ", you are the dealer, starting hand",
        [", перший добір"] = ", first draw",
    };
}