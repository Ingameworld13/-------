namespace Ipatsu.Core;

public static class TileSet
{
    /// <summary>
    /// Повний комплект із 136 кісток (по 4 копії кожного з 34 видів).
    /// Якщо <paramref name="redFives"/> = true, копія №0 кожної числової п'ятірки стає червоною (акадора).
    /// </summary>
    public static List<Tile> CreateFullSet(bool redFives = false)
    {
        var tiles = new List<Tile>(Tile.Count);
        foreach (var kind in TileKind.All())
        {
            for (var copy = 0; copy < Tile.CopiesPerKind; copy++)
            {
                var isRed = redFives && kind.IsNumbered && kind.Value == 5 && copy == 0;
                tiles.Add(new Tile(kind, copy, isRed));
            }
        }

        return tiles;
    }
}
