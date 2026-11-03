using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>
/// Д4. Полотно столу: скиди, злиття, руки суперників, дора, рука людини внизу.
/// Людина обирає кістку подвійним кліком (перший клік піднімає, другий скидає).
/// </summary>
public sealed class TableCanvas : Control
{
    private const float WorldSize = 740f;
    private const float DiscardW = 28f;
    private const float DiscardH = 37f;
    private const float BackW = 36f;
    private const float BackH = 49f;
    private const float TopMargin = 40f;

    private static readonly Color Felt = Color.FromArgb(30, 94, 64);
    private static readonly IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> NoRiichi =
        new Dictionary<TileKind, IReadOnlyList<TileKind>>();
    private static readonly Font LabelFont = new("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Pixel);
    private static readonly Font InfoFont = new("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
    private static readonly Font SmallFont = new("Segoe UI", 12f, FontStyle.Regular, GraphicsUnit.Pixel);
    private static readonly StringFormat Centered = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private static readonly Brush PanelBrush = new SolidBrush(Color.FromArgb(220, 18, 56, 38));
    private static readonly Pen PanelPen = new(Color.FromArgb(150, 200, 230, 200), 1.5f);

    private readonly GameController _controller;
    private readonly List<(RectangleF Rect, Tile Tile)> _handHits = new();
    private int? _selectedId;
    private int? _hoverId;
    private Round? _riichiRound;
    private string _riichiKey = string.Empty;
    private IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> _riichiOptions = NoRiichi;
    private Round? _hintRound;
    private string _hintKey = string.Empty;
    private IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> _hintTenpai = NoRiichi;
    private IReadOnlyList<TileKind> _hintWaits = Array.Empty<TileKind>();

    public TableCanvas(GameController controller)
    {
        _controller = controller;
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Felt;
    }

    /// <summary>Режим вибору кістки для скиду з Риити (дозволені лише скиди, що дають тенпай).</summary>
    public bool RiichiMode { get; set; }

    /// <summary>Людина підтвердила скид кістки (другий клік).</summary>
    public event Action<Tile>? TileChosen;

    /// <summary>Скиди людини, після яких можна оголосити Риити (кешується між кадрами).</summary>
    public IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> RiichiOptions
    {
        get
        {
            var round = _controller.Round;
            if (round is null || _controller.State != ControllerState.WaitingForHumanTurn)
            {
                return NoRiichi;
            }

            var me = round.Players[_controller.HumanSeat];
            var key = $"{round.CurrentSeat}|{round.Phase}|{me.Hand.Count}|{me.LastDraw?.Id}|{me.Discards.Count}";
            if (!ReferenceEquals(round, _riichiRound) || key != _riichiKey)
            {
                _riichiRound = round;
                _riichiKey = key;
                _riichiOptions = round.RiichiOptions();
            }

            return _riichiOptions;
        }
    }

    public void ClearSelection()
    {
        _selectedId = null;
        Invalidate();
    }

    internal static string WindName(TileKind wind) =>
        wind == TileKind.East ? "Схід" : wind == TileKind.South ? "Південь" : wind == TileKind.West ? "Захід" : "Північ";

    // ---------- Миша ----------

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitTile(e.Location);
        var id = hit?.Id;
        if (id != _hoverId)
        {
            _hoverId = id;
            var round = _controller.Round;
            Cursor = hit is { } t && round is not null && CanPick(round, t) ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverId = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right)
        {
            ClearSelection();
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        var round = _controller.Round;
        if (HitTile(e.Location) is not { } tile || round is null || !CanPick(round, tile))
        {
            ClearSelection();
            return;
        }

        if (_selectedId == tile.Id)
        {
            _selectedId = null;
            Invalidate();
            TileChosen?.Invoke(tile);
        }
        else
        {
            _selectedId = tile.Id;
            Invalidate();
        }
    }

    private Tile? HitTile(Point point)
    {
        for (var i = _handHits.Count - 1; i >= 0; i--)
        {
            if (_handHits[i].Rect.Contains(point))
            {
                return _handHits[i].Tile;
            }
        }

        return null;
    }

    private bool CanPick(Round round, Tile tile)
    {
        if (_controller.State != ControllerState.WaitingForHumanTurn)
        {
            return false;
        }

        var me = round.Players[_controller.HumanSeat];
        if (round.MustDiscardDrawnTile)
        {
            return me.LastDraw is { } draw && draw.Id == tile.Id;
        }

        return !RiichiMode || RiichiOptions.ContainsKey(tile.Kind);
    }

    // ---------- Малювання ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.Clear(Felt);

        var round = _controller.Round;
        if (round is null)
        {
            return;
        }

        if (_controller.State != ControllerState.WaitingForHumanTurn)
        {
            _selectedId = null;
        }

        var human = _controller.HumanSeat;
        var (tw, th) = HandTileSize();
        var worldW = (float)Width;
        var worldH = Math.Max(100f, Height - (th + 34f) - TopMargin);
        var scale = Math.Min(worldW, worldH) / WorldSize;
        var cx = worldW / 2f;
        var cy = TopMargin + (worldH / 2f);
        var faceUp = round.IsEnded;

        for (var rel = 0; rel < Round.PlayerCount; rel++)
        {
            var seat = (human + rel) % Round.PlayerCount;
            var saved = g.Save();
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(scale, scale);
            g.RotateTransform(-90f * rel);
            DrawSeatZone(g, round, seat, rel, faceUp);
            g.Restore(saved);
        }

        var centerState = g.Save();
        g.TranslateTransform(cx, cy);
        g.ScaleTransform(scale, scale);
        DrawCenter(g, round);
        g.Restore(centerState);

        DrawLabels(g, round, human, TopMargin + worldH);
        DrawHumanHand(g, round, human, tw, th);
        if (!round.IsEnded)
        {
            DrawWaitPanel(g, round, human, th);
        }
        DrawRonBar(g);
    }

    private (float Width, float Height) HandTileSize()
    {
        var tw = Math.Clamp((Width - 300f) / 14f, 30f, 58f);
        return (tw, tw * 1.4f);
    }

    private static void DrawSeatZone(Graphics g, Round round, int seat, int rel, bool faceUp)
    {
        var p = round.Players[seat];

        // Скиди: 6 в ряд, під центром столу.
        const float x0 = -3f * DiscardW;
        const float y0 = 92f;
        for (var i = 0; i < p.Discards.Count; i++)
        {
            var d = p.Discards[i];
            var rect = new RectangleF(x0 + ((i % 6) * DiscardW), y0 + ((i / 6) * (DiscardH + 2f)), DiscardW - 1f, DiscardH);
            Color? outline = ReferenceEquals(d, round.LastDiscard)
                ? Color.Gold
                : d.IsRiichiDeclaration ? Color.OrangeRed : null;
            TileRenderer.Draw(g, rect, d.Tile, dim: d.Called, outline: outline);
        }

        if (rel == 0)
        {
            return; // Руку й злиття людини малюємо окремо, без повороту.
        }

        // Рука суперника: сорочкою догори (після раунду — відкрита).
        var hasDraw = p.LastDraw is not null;
        var meldW = MeldRowWidth(p.Melds, BackW);
        var total = (p.Hand.Count * BackW) + (hasDraw ? 8f : 0f) + (p.Melds.Count > 0 ? 14f + meldW : 0f);
        var x = -total / 2f;
        var lastId = p.LastDraw?.Id;
        for (var i = 0; i < p.Hand.Count; i++)
        {
            var tile = p.Hand[i];
            if (hasDraw && tile.Id == lastId)
            {
                continue;
            }

            TileRenderer.Draw(g, new RectangleF(x, 292f, BackW - 1f, BackH), tile, faceDown: !faceUp);
            x += BackW;
        }

        if (hasDraw)
        {
            var draw = p.Hand.First(t => t.Id == lastId);
            TileRenderer.Draw(g, new RectangleF(x + 8f, 292f, BackW - 1f, BackH), draw, faceDown: !faceUp);
        }

        // Злиття суперника — в тому ж ряду, одразу після руки.
        var meldStart = (-total / 2f) + (p.Hand.Count * BackW) + (hasDraw ? 8f : 0f) + 14f;
        DrawMeldRow(g, p.Melds, meldStart, 292f, BackW, BackH);
    }

    private static float MeldRowWidth(IReadOnlyList<Meld> melds, float tileW) =>
        melds.Sum(m => (m.Tiles.Count * (tileW + 1f)) + 10f);

    private static void DrawMeldRow(Graphics g, IReadOnlyList<Meld> melds, float x, float y, float w, float h)
    {
        foreach (var meld in melds)
        {
            for (var i = 0; i < meld.Tiles.Count; i++)
            {
                var closedKanBack = !meld.IsOpen && meld.Kind == MeldKind.Kan && (i == 0 || i == meld.Tiles.Count - 1);
                TileRenderer.Draw(g, new RectangleF(x, y, w, h), meld.Tiles[i], faceDown: closedKanBack);
                x += w + 1f;
            }

            x += 10f;
        }
    }

    private static void DrawCenter(Graphics g, Round round)
    {
        using var panel = TileRenderer.RoundedRect(new RectangleF(-92f, -92f, 184f, 184f), 14f);
        g.FillPath(PanelBrush, panel);
        g.DrawPath(PanelPen, panel);

        DrawCenterText(g, $"Вітер: {WindName(round.RoundWind)}   Стіна: {round.Wall.RemainingLive}", -84f, InfoFont);
        DrawCenterText(g, $"Ставки Риити: {round.RiichiSticks}", -62f, SmallFont);
        DrawCenterText(g, "Дора", -40f, SmallFont);

        var indicators = round.Wall.DoraIndicators;
        for (var i = 0; i < Wall.MaxDoraIndicators; i++)
        {
            var rect = new RectangleF(-80f + (i * 32f), -18f, 28f, 38f);
            if (i < indicators.Count)
            {
                TileRenderer.Draw(g, rect, indicators[i]);
            }
            else
            {
                TileRenderer.Draw(g, rect, null, faceDown: true);
            }
        }

        DrawCenterText(g, $"Дилер: {round.Players[round.DealerSeat].Name}", 30f, SmallFont);
        DrawCenterText(g, round.IsEnded ? "Раунд завершено" : $"Хід: {round.CurrentPlayer.Name}", 52f, SmallFont);
    }

    private static void DrawCenterText(Graphics g, string text, float y, Font font) =>
        g.DrawString(text, font, Brushes.White, new RectangleF(-92f, y, 184f, 20f), Centered);

    private void DrawLabels(Graphics g, Round round, int human, float worldH)
    {
        for (var rel = 0; rel < Round.PlayerCount; rel++)
        {
            var seat = (human + rel) % Round.PlayerCount;
            var p = round.Players[seat];
            var text = $"{WindName(round.SeatWind(seat))}{(round.IsDealer(seat) ? " (дилер)" : string.Empty)}  {p.Name}  {p.Points}{(p.IsRiichi ? "  РИИТИ" : string.Empty)}";
            var active = !round.IsEnded && seat == round.CurrentSeat;
            var (x, y, align) = rel switch
            {
                0 => (10f, worldH - 30f, StringAlignment.Near),
                1 => (Width - 10f, 10f, StringAlignment.Far),
                2 => (Width / 2f, 10f, StringAlignment.Center),
                _ => (10f, 10f, StringAlignment.Near),
            };
            DrawLabel(g, text, active, x, y, align);
        }
    }

    private static void DrawLabel(Graphics g, string text, bool active, float x, float y, StringAlignment align)
    {
        var size = g.MeasureString(text, LabelFont);
        var w = size.Width + 16f;
        var h = size.Height + 6f;
        var left = align switch
        {
            StringAlignment.Near => x,
            StringAlignment.Far => x - w,
            _ => x - (w / 2f),
        };
        var rect = new RectangleF(left, y, w, h);
        using var path = TileRenderer.RoundedRect(rect, 8f);
        using var back = new SolidBrush(active ? Color.FromArgb(240, 255, 225, 110) : Color.FromArgb(160, 0, 0, 0));
        g.FillPath(back, path);
        g.DrawString(text, LabelFont, active ? Brushes.Black : Brushes.White, rect, Centered);
    }

    private void DrawHumanHand(Graphics g, Round round, int human, float tw, float th)
    {
        _handHits.Clear();
        var me = round.Players[human];
        var baseY = Height - th - 12f;
        var tiles = me.Hand.ToList();
        Tile? draw = null;
        if (me.LastDraw is { } last)
        {
            var index = tiles.FindIndex(t => t.Id == last.Id);
            if (index >= 0)
            {
                draw = tiles[index];
                tiles.RemoveAt(index);
            }
        }

        var x = 16f;
        foreach (var tile in tiles)
        {
            DrawHandTile(g, round, tile, x, baseY, tw, th);
            x += tw + 2f;
        }

        if (draw is { } drawn)
        {
            x += 14f;
            DrawHandTile(g, round, drawn, x, baseY, tw, th);
        }

        var meldW = tw * 0.7f;
        var meldH = th * 0.7f;
        var total = MeldRowWidth(me.Melds, meldW);
        DrawMeldRow(g, me.Melds, Width - 16f - total, Height - meldH - 12f, meldW, meldH);
    }

    private void DrawHandTile(Graphics g, Round round, Tile tile, float x, float baseY, float tw, float th)
    {
        var turn = _controller.State == ControllerState.WaitingForHumanTurn;
        var pickable = CanPick(round, tile);
        var selected = _selectedId == tile.Id;
        var lift = selected ? 14f : (_hoverId == tile.Id && pickable ? 6f : 0f);
        var rect = new RectangleF(x, baseY - lift, tw, th);
        Color? outline = selected ? Color.Gold : (turn && RiichiMode && pickable ? Color.OrangeRed : null);
        var dim = turn && !pickable;
        TileRenderer.Draw(g, rect, tile, dim: dim, outline: outline);
        _handHits.Add((new RectangleF(x, baseY - 14f, tw, th + 14f), tile));
    }

    /// <summary>
    /// Скиди, що дають тенпай (рука з 14 кісток), і очікування тенпай-руки з 13 кісток; перераховується лише при зміні руки.
    /// </summary>
    private void RefreshHintCache(Round round)
    {
        var me = round.Players[_controller.HumanSeat];
        var key = $"{round.CurrentSeat}|{round.Phase}|{me.Hand.Count}|{me.LastDraw?.Id}|{me.Discards.Count}|{me.Melds.Count}";
        if (ReferenceEquals(round, _hintRound) && key == _hintKey)
        {
            return;
        }

        _hintRound = round;
        _hintKey = key;
        var concealed = me.ConcealedCounts();
        _hintTenpai = HandAnalyzer.TenpaiDiscards(concealed, me.Melds.Count, me.MeldedCounts());
        _hintWaits = HandAnalyzer.GetWaits(concealed, me.Melds.Count, me.MeldedCounts());
    }

    private TileKind? FocusedKind(Round round, int human)
    {
        if ((_selectedId ?? _hoverId) is not { } focusId)
        {
            return null;
        }

        foreach (var tile in round.Players[human].Hand)
        {
            if (tile.Id == focusId)
            {
                return tile.Kind;
            }
        }

        return null;
    }

    /// <summary>
    /// Постійна підказка: яких кісток вам не вистачає для перемоги і скільки їх ще лишилось у грі (×N).
    /// Під час вашого ходу (14 кісток) — окремий рядок для кожного скиду, що дає тенпай; інакше — очікування вашої руки.
    /// Рядок кістки під курсором (або піднятої) виділяється. Для Риити позначено, чи воно можливе.
    /// </summary>
    private void DrawWaitPanel(Graphics g, Round round, int human, float th)
    {
        RefreshHintCache(round);
        var visible = round.VisibleTileCounts(human);
        int Left(TileKind kind) => Math.Max(0, Tile.CopiesPerKind - visible[kind.Index]);

        var rows = new List<(TileKind? Discard, IReadOnlyList<TileKind> Waits)>();
        string title;
        if (_hintTenpai.Count > 0)
        {
            title = "Що потрібно для перемоги (залежно від скиду):";
            foreach (var option in _hintTenpai.OrderByDescending(o => o.Value.Sum(Left)).ThenBy(o => o.Key.Index).Take(5))
            {
                rows.Add((option.Key, option.Value));
            }
        }
        else if (_hintWaits.Count > 0)
        {
            title = "Ви чекаєте на:";
            rows.Add((null, _hintWaits));
        }
        else
        {
            return;
        }

        var me = round.Players[human];
        var riichiPossible = _controller.State == ControllerState.WaitingForHumanTurn && me.IsHandClosed && !me.IsRiichi;
        var focus = FocusedKind(round, human);
        var options = RiichiOptions;

        const float tileW = 26f;
        const float tileH = 36f;
        const float itemW = 58f;
        const float rowH = 44f;
        const float prefixW = 62f;
        const float markW = 150f;

        var titleSize = g.MeasureString(title, LabelFont);
        var widest = rows.Max(r => (r.Discard is null ? 0f : prefixW) + (r.Waits.Count * itemW) + (r.Discard is not null && riichiPossible ? markW : 0f));
        var width = Math.Max(titleSize.Width, widest) + 24f;
        var height = 30f + (rows.Count * rowH) + 6f;
        var x = 16f;
        var y = Height - th - 12f - 14f - height - 8f;

        var panel = new RectangleF(x, y, width, height);
        using (var path = TileRenderer.RoundedRect(panel, 8f))
        using (var back = new SolidBrush(Color.FromArgb(225, 10, 30, 22)))
        {
            g.FillPath(back, path);
        }

        g.DrawString(title, LabelFont, Brushes.White, x + 12f, y + 6f);
        for (var i = 0; i < rows.Count; i++)
        {
            var (discard, waits) = rows[i];
            var ry = y + 30f + (i * rowH);
            if (discard is { } d && focus == d)
            {
                using var pen = new Pen(Color.Gold, 2f);
                using var focusPath = TileRenderer.RoundedRect(new RectangleF(x + 6f, ry - 2f, width - 12f, rowH - 2f), 6f);
                g.DrawPath(pen, focusPath);
            }

            var ix = x + 12f;
            if (discard is { } discardKind)
            {
                TileRenderer.Draw(g, new RectangleF(ix, ry + 2f, tileW, tileH), new Tile(discardKind, 0));
                g.DrawString("→", InfoFont, Brushes.White, new RectangleF(ix + tileW, ry + 2f, prefixW - tileW, tileH), Centered);
                ix += prefixW;
            }

            var total = 0;
            foreach (var wait in waits)
            {
                var left = Left(wait);
                total += left;
                TileRenderer.Draw(g, new RectangleF(ix, ry + 2f, tileW, tileH), new Tile(wait, 0), dim: left == 0);
                g.DrawString($"×{left}", SmallFont, left == 0 ? Brushes.OrangeRed : Brushes.White,
                    new RectangleF(ix + tileW, ry + 2f, itemW - tileW, tileH), Centered);
                ix += itemW;
            }

            if (discard is { } kind && riichiPossible)
            {
                var (text, brush) = total == 0
                    ? ("Риити неможливе: все вичерпано", Brushes.OrangeRed)
                    : options.ContainsKey(kind) ? ("Риити можливе", Brushes.LightGreen) : (string.Empty, Brushes.White);
                g.DrawString(text, SmallFont, brush, new RectangleF(ix + 4f, ry + 2f, markW, tileH), new StringFormat { LineAlignment = StringAlignment.Center });
            }
        }
    }

    private void DrawRonBar(Graphics g)
    {
        if (_controller.RonTimeLeft is not { } left)
        {
            return;
        }

        var fraction = (float)Math.Clamp(left / GameController.RonTimeLimit, 0d, 1d);
        var full = Width * 0.4f;
        var rect = new RectangleF((Width - full) / 2f, 48f, full, 10f);
        g.FillRectangle(Brushes.DimGray, rect);
        g.FillRectangle(Brushes.OrangeRed, rect.X, rect.Y, rect.Width * fraction, rect.Height);
        g.DrawString($"Конфлікт Рон: {left.TotalSeconds:0.0} с", SmallFont, Brushes.White,
            new RectangleF(rect.X, rect.Bottom + 2f, rect.Width, 18f), Centered);
    }
}
