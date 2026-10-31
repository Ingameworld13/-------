namespace Ipatsu.Core;

/// <summary>Масть (тип) кістки.</summary>
public enum Suit
{
    /// <summary>Медяки.</summary>
    Pin = 0,

    /// <summary>Бамбук.</summary>
    Sou = 1,

    /// <summary>Тьми.</summary>
    Man = 2,

    /// <summary>Вітри: 1 = схід, 2 = південь, 3 = захід, 4 = північ.</summary>
    Wind = 3,

    /// <summary>Дракони: 1 = білий, 2 = червоний, 3 = зелений (порядок дори: білий &gt; червоний &gt; зелений &gt; білий).</summary>
    Dragon = 4,
}

public static class SuitExtensions
{
    /// <summary>Кількість різних значень у масті (9 для числових, 4 для вітрів, 3 для драконів).</summary>
    public static int ValueCount(this Suit suit) => suit switch
    {
        Suit.Pin or Suit.Sou or Suit.Man => 9,
        Suit.Wind => 4,
        Suit.Dragon => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(suit)),
    };

    /// <summary>Числова масть (медяк, бамбук, тьми), з якої складаються послідовності.</summary>
    public static bool IsNumbered(this Suit suit) => suit is Suit.Pin or Suit.Sou or Suit.Man;

    /// <summary>Благородна масть (вітри та дракони).</summary>
    public static bool IsHonor(this Suit suit) => suit is Suit.Wind or Suit.Dragon;
}
