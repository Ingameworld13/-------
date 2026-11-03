namespace Ipatsu.Core;

/// <summary>
/// Розпізнає таємну послідовність клавіш (пасхалка): клавіші подаються по одній, код спрацьовує,
/// коли останні натиснуті клавіші збігаються з кодом точно в заданому порядку.
/// </summary>
public sealed class SecretCode
{
    private readonly string[] _code;
    private readonly Queue<string> _recent = new();

    public SecretCode(IEnumerable<string> code)
    {
        ArgumentNullException.ThrowIfNull(code);
        _code = code.ToArray();
        if (_code.Length == 0)
        {
            throw new ArgumentException("Код не може бути порожнім.", nameof(code));
        }
    }

    /// <summary>Подає наступну клавішу; true — код щойно введено повністю.</summary>
    public bool Push(string key)
    {
        _recent.Enqueue(key);
        while (_recent.Count > _code.Length)
        {
            _recent.Dequeue();
        }

        return _recent.Count == _code.Length && _recent.SequenceEqual(_code, StringComparer.OrdinalIgnoreCase);
    }

    public void Reset() => _recent.Clear();
}
