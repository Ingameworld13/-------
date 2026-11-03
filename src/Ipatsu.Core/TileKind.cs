namespace Ipatsu.Core;

/// <summary>
/// Один з 34 унікальних видів кісток (без урахування копії).
/// Значення за замовчуванням (default) не є коректним видом кістки.
/// </summary>
public readonly record struct TileKind : IComparable<TileKind>
{
    public const int Count = 34;

    public static readonly TileKind East = new(Suit.Wind, 1);
    public static readonly TileKind South = new(Suit.Wind, 2);
    public static readonly TileKind West = new(Suit.Wind, 3);
    public static readonly TileKind North = new(Suit.Wind, 4);
    public static readonly TileKind White = new(Suit.Dragon, 1);
    public static readonly TileKind Red = new(Suit.Dragon, 2);
    public static readonly TileKind Green = new(Suit.Dragon, 3);

    public Suit Suit { get; }

    public int Value { get; }

    public TileKind(Suit suit, int value)
    {
        if (!Enum.IsDefined(suit))
        {
            throw new ArgumentOutOfRangeException(nameof(suit));
        }

        if (value < 1 || value > suit.ValueCount())
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, $"Недопустиме значення для масті {suit}.");
        }

        Suit = suit;
        Value = value;
    }

    /// <summary>Порядковий номер виду 0..33: Pin 0-8, Sou 9-17, Man 18-26, вітри 27-30, дракони 31-33.</summary>
    public int Index => Suit switch
    {
        Suit.Wind => 26 + Value,
        Suit.Dragon => 30 + Value,
        _ => ((int)Suit * 9) + Value - 1,
    };

    public static TileKind FromIndex(int index)
    {
        if ((uint)index >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "Індекс має бути в діапазоні 0..33.");
        }

        if (index < 27)
        {
            return new TileKind((Suit)(index / 9), (index % 9) + 1);
        }

        return index < 31
            ? new TileKind(Suit.Wind, index - 26)
            : new TileKind(Suit.Dragon, index - 30);
    }

    /// <summary>Усі 34 види у порядку індексів.</summary>
    public static IEnumerable<TileKind> All()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return FromIndex(i);
        }
    }

    public bool IsNumbered => Suit.IsNumbered();

    /// <summary>Благородна кістка (вітер або дракон).</summary>
    public bool IsHonor => Suit.IsHonor();

    /// <summary>Термінал: числова кістка з номіналом 1 або 9.</summary>
    public bool IsTerminal => IsNumbered && (Value == 1 || Value == 9);

    /// <summary>Проста кістка: числова з номіналом 2..8 (для яку «Тільки прості»).</summary>
    public bool IsSimple => IsNumbered && Value is >= 2 and <= 8;

    public bool IsTerminalOrHonor => IsHonor || IsTerminal;

    /// <summary>
    /// Дора за індикатором: 1&gt;2&gt;...&gt;9&gt;1, схід&gt;південь&gt;захід&gt;північ&gt;схід, білий&gt;червоний&gt;зелений&gt;білий.
    /// </summary>
    public TileKind DoraFromIndicator() => new(Suit, (Value % Suit.ValueCount()) + 1);

    public int CompareTo(TileKind other) => Index.CompareTo(other.Index);

    /// <summary>Коротке позначення: 1p 5s 9m, E S W N, Wh Rd Gr.</summary>
    public override string ToString() => Suit switch
    {
        Suit.Pin => $"{Value}p",
        Suit.Sou => $"{Value}s",
        Suit.Man => $"{Value}m",
        Suit.Wind => Value switch { 1 => "E", 2 => "S", 3 => "W", _ => "N" },
        _ => Value switch { 1 => "Wh", 2 => "Rd", _ => "Gr" },
    };

    /// <summary>Назва українською, наприклад «5 бамбук», «Схід», «Білий дракон».</summary>
    public string DisplayName => Suit switch
    {
        Suit.Pin => Loc.T("{0} медяк", Value),
        Suit.Sou => Loc.T("{0} бамбук", Value),
        Suit.Man => Loc.T("{0} тьми", Value),
        Suit.Wind => Value switch { 1 => Loc.T("Схід"), 2 => Loc.T("Південь"), 3 => Loc.T("Захід"), _ => Loc.T("Північ") },
        _ => Value switch { 1 => Loc.T("Білий дракон"), 2 => Loc.T("Червоний дракон"), _ => Loc.T("Зелений дракон") },
    };

    public static bool TryParse(string? text, out TileKind kind)
    {
        kind = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        text = text.Trim();
        switch (text)
        {
            case "E": kind = East; return true;
            case "S": kind = South; return true;
            case "W": kind = West; return true;
            case "N": kind = North; return true;
            case "Wh": kind = White; return true;
            case "Rd": kind = Red; return true;
            case "Gr": kind = Green; return true;
        }

        if (text.Length == 2 && text[0] is >= '1' and <= '9')
        {
            var suit = text[1] switch { 'p' => (Suit?)Suit.Pin, 's' => Suit.Sou, 'm' => Suit.Man, _ => null };
            if (suit is { } s)
            {
                kind = new TileKind(s, text[0] - '0');
                return true;
            }
        }

        return false;
    }

    public static TileKind Parse(string text) =>
        TryParse(text, out var kind)
            ? kind
            : throw new FormatException($"Невідома кістка: '{text}'.");

    /// <summary>
    /// Розбирає запис руки: групи цифр з мастю («123m 456p 11s») і окремі благородні («E E Wh»).
    /// </summary>
    public static List<TileKind> ParseMany(string text)
    {
        var result = new List<TileKind>();
        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var last = token[^1];
            if (token.Length > 1 && last is 'p' or 's' or 'm' && token[..^1].All(char.IsAsciiDigit))
            {
                foreach (var digit in token[..^1])
                {
                    result.Add(Parse($"{digit}{last}"));
                }
            }
            else
            {
                result.Add(Parse(token));
            }
        }

        return result;
    }
}
