using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Д4. Малювання кісток через GDI+ (власний простий стиль).</summary>
internal static class TileRenderer
{
    private static readonly Dictionary<(string Family, int Size4), Font> FontCache = new();
    private static readonly string CjkFamily = PickCjkFamily();
    private static readonly bool HasCjk = CjkFamily != "Segoe UI";
    private static readonly StringFormat Center = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private static readonly Brush FaceBrush = new SolidBrush(Color.FromArgb(248, 245, 230));
    private static readonly Brush BackBrush = new SolidBrush(Color.FromArgb(24, 110, 96));
    private static readonly Brush DimBrush = new SolidBrush(Color.FromArgb(120, 40, 40, 40));
    private static readonly Pen EdgePen = new(Color.FromArgb(110, 100, 80), 1f);
    private static readonly Pen BackPen = new(Color.FromArgb(10, 60, 50), 1f);

    /// <summary>
    /// Малює кістку в прямокутнику <paramref name="r"/>.
    /// </summary>
    /// <param name="faceDown">Сорочкою догори.</param>
    /// <param name="dim">Затемнити (недоступна кістка або вкрадений скид).</param>
    /// <param name="outline">Кольорова рамка (виділення).</param>
    public static void Draw(Graphics g, RectangleF r, Tile? tile, bool faceDown = false, bool dim = false, Color? outline = null)
    {
        using var path = RoundedRect(r, Math.Min(r.Width, r.Height) * 0.14f);
        if (faceDown || tile is null)
        {
            g.FillPath(BackBrush, path);
            g.DrawPath(BackPen, path);
            return;
        }

        g.FillPath(FaceBrush, path);
        DrawFace(g, r, tile.Value);
        g.DrawPath(EdgePen, path);
        if (dim)
        {
            g.FillPath(DimBrush, path);
        }

        if (outline is { } color)
        {
            using var pen = new Pen(color, Math.Max(2f, r.Width * 0.09f));
            g.DrawPath(pen, path);
        }
    }

    internal static GraphicsPath RoundedRect(RectangleF r, float radius)
    {
        var d = Math.Max(1f, radius * 2f);
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static void DrawFace(Graphics g, RectangleF r, Tile tile)
    {
        var kind = tile.Kind;
        if (kind.IsNumbered)
        {
            var (color, letter) = kind.Suit switch
            {
                Suit.Man => (Color.FromArgb(190, 30, 30), "m"),
                Suit.Pin => (Color.FromArgb(30, 70, 170), "p"),
                _ => (Color.FromArgb(20, 120, 50), "s"),
            };
            if (tile.IsRed)
            {
                color = Color.FromArgb(235, 0, 0);
            }

            using var brush = new SolidBrush(color);
            var top = new RectangleF(r.X, r.Y + (r.Height * 0.03f), r.Width, r.Height * 0.6f);
            var bottom = new RectangleF(r.X, r.Y + (r.Height * 0.58f), r.Width, r.Height * 0.4f);
            g.DrawString(kind.Value.ToString(), GetFont("Segoe UI", r.Height * 0.46f), brush, top, Center);
            g.DrawString(letter, GetFont("Segoe UI", r.Height * 0.27f), brush, bottom, Center);
            if (tile.IsRed)
            {
                var d = r.Width * 0.16f;
                g.FillEllipse(Brushes.Red, r.X + (r.Width * 0.1f), r.Y + (r.Height * 0.06f), d, d);
            }

            return;
        }

        if (kind == TileKind.White)
        {
            using var pen = new Pen(Color.FromArgb(40, 70, 160), Math.Max(1.5f, r.Width * 0.07f));
            var inner = RectangleF.Inflate(r, -r.Width * 0.22f, -r.Height * 0.22f);
            g.DrawRectangle(pen, inner.X, inner.Y, inner.Width, inner.Height);
            return;
        }

        string text;
        Color textColor;
        if (kind.Suit == Suit.Wind)
        {
            text = HasCjk
                ? kind.Value switch { 1 => "\u6771", 2 => "\u5357", 3 => "\u897f", _ => "\u5317" }
                : kind.Value switch { 1 => "E", 2 => "S", 3 => "W", _ => "N" };
            textColor = Color.FromArgb(30, 30, 30);
        }
        else if (kind == TileKind.Red)
        {
            text = HasCjk ? "\u4e2d" : "R";
            textColor = Color.FromArgb(200, 20, 20);
        }
        else
        {
            text = HasCjk ? "\u767c" : "G";
            textColor = Color.FromArgb(20, 130, 50);
        }

        using var honorBrush = new SolidBrush(textColor);
        g.DrawString(text, GetFont(HasCjk ? CjkFamily : "Segoe UI", r.Height * 0.6f), honorBrush, r, Center);
    }

    private static Font GetFont(string family, float px)
    {
        var key = (family, (int)MathF.Round(px * 4f));
        if (!FontCache.TryGetValue(key, out var font))
        {
            font = new Font(family, Math.Max(1f, px), FontStyle.Bold, GraphicsUnit.Pixel);
            FontCache[key] = font;
        }

        return font;
    }

    private static string PickCjkFamily()
    {
        using var fonts = new InstalledFontCollection();
        var names = fonts.Families.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var candidate in new[] { "Yu Gothic UI", "Microsoft YaHei UI", "MS Gothic", "SimSun", "Meiryo UI" })
        {
            if (names.Contains(candidate))
            {
                return candidate;
            }
        }

        return "Segoe UI";
    }
}
