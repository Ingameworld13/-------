using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Ipatsu.Core;
using Ipatsu.Core.Animation;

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
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly AnimationTracker _animations;
    private readonly System.Windows.Forms.Timer _animationTimer = new() { Interval = 15 };
    private long _now;
    private readonly List<(RectangleF Rect, Tile Tile)> _handHits = new();
    private int? _selectedId;
    private int? _hoverId;
    private Round? _riichiRound;
    private string _riichiKey = string.Empty;
    private IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> _riichiOptions = NoRiichi;
    private Round? _hintRound;
    private string _hintKey = string.Empty;
    private IReadOnlyDictionary<TileKind, IReadOnlyList<TileKind>> _hintTenpai = NoRiichi;

    public TableCanvas(GameController controller)
    {
        _controller = controller;
        _animations = new AnimationTracker(controller.HumanSeat);
        _animationTimer.Tick += (_, _) =>
        {
            if (!_animations.IsAnimating(_clock.ElapsedMilliseconds))
            {
                _animationTimer.Stop();
            }

            Invalidate();
        };
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Felt;
    }

    /// <summary>Режим вибору кістки для скиду з Риити (дозволені лише скиди, що дають тенпай).</summary>
    public bool RiichiMode { get; set; }

    /// <summary>Анімації столу; вимкнені — кадри малюються без переходів.</summary>
    public bool AnimationsEnabled
    {
        get => _animations.Enabled;
        set => _animations.Enabled = value;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animationTimer.Dispose();
        }

        base.Dispose(disposing);
    }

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
        wind.DisplayName;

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

        _now = _clock.ElapsedMilliseconds;
        _animations.Observe(round, _now);
        if (_animations.IsAnimating(_now) && !_animationTimer.Enabled)
        {
            _animationTimer.Start();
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
        DrawBanner(g, human, cx, cy, scale);
    }

    private (float Width, float Height) HandTileSize()
    {
        var tw = Math.Clamp((Width - 300f) / 14f, 30f, 58f);
        return (tw, tw * 1.4f);
    }

    private void DrawSeatZone(Graphics g, Round round, int seat, int rel, bool faceUp)
    {
        var p = round.Players[seat];

        // Скиди: 6 в ряд, під центром столу.
        const float x0 = -3f * DiscardW;
        const float y0 = 92f;
        for (var i = 0; i < p.Discards.Count; i++)
        {
            var d = p.Discards[i];
            var rect = new RectangleF(x0 + ((i % 6) * DiscardW), y0 + ((i / 6) * (DiscardH + 2f)), DiscardW - 1f, DiscardH);
            if (i == p.Discards.Count - 1)
            {
                rect = SlideIn(rect, _animations.DiscardProgress(seat, _now), 190f, 0.45f);
            }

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

            var dealt = DealStep(i, p.Hand.Count);
            if (dealt > 0f)
            {
                TileRenderer.Draw(g, new RectangleF(x, 292f - ((1f - dealt) * 36f), BackW - 1f, BackH), tile, faceDown: !faceUp);
            }

            x += BackW;
        }

        if (hasDraw)
        {
            var draw = p.Hand.First(t => t.Id == lastId);
            var drawY = 292f - ((1f - AnimationTracker.EaseOut(_animations.DrawProgress(seat, _now))) * 40f);
            TileRenderer.Draw(g, new RectangleF(x + 8f, drawY, BackW - 1f, BackH), draw, faceDown: !faceUp);
        }

        // Злиття суперника — в тому ж ряду, одразу після руки.
        var meldStart = (-total / 2f) + (p.Hand.Count * BackW) + (hasDraw ? 8f : 0f) + 14f;
        DrawMeldRow(g, p.Melds, meldStart, 292f, BackW, BackH, _animations.MeldProgress(seat, _now));
    }

    private static float MeldRowWidth(IReadOnlyList<Meld> melds, float tileW) =>
        melds.Sum(m => (m.Tiles.Count * (tileW + 1f)) + 10f);

    private static void DrawMeldRow(Graphics g, IReadOnlyList<Meld> melds, float x, float y, float w, float h, float lastProgress = 1f)
    {
        foreach (var meld in melds)
        {
            for (var i = 0; i < meld.Tiles.Count; i++)
            {
                var closedKanBack = !meld.IsOpen && meld.Kind == MeldKind.Kan && (i == 0 || i == meld.Tiles.Count - 1);
                var drop = ReferenceEquals(meld, melds[^1]) ? (1f - AnimationTracker.EaseOut(lastProgress)) * -30f : 0f;
                TileRenderer.Draw(g, new RectangleF(x, y + drop, w, h), meld.Tiles[i], faceDown: closedKanBack);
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

        DrawCenterText(g, Loc.T("Вітер: {0}   Стіна: {1}", WindName(round.RoundWind), round.Wall.RemainingLive), -84f, InfoFont);
        DrawCenterText(g, Loc.T("Ставки Риити: {0}", round.RiichiSticks), -62f, SmallFont);
        DrawCenterText(g, Loc.T("Дора"), -40f, SmallFont);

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

        DrawCenterText(g, Loc.T("Дилер: {0}", round.Players[round.DealerSeat].Name), 30f, SmallFont);
        DrawCenterText(g, round.IsEnded ? Loc.T("Раунд завершено") : Loc.T("Хід: {0}", round.CurrentPlayer.Name), 52f, SmallFont);
    }

    private static void DrawCenterText(Graphics g, string text, float y, Font font) =>
        g.DrawString(text, font, Brushes.White, new RectangleF(-92f, y, 184f, 20f), Centered);

    private void DrawLabels(Graphics g, Round round, int human, float worldH)
    {
        for (var rel = 0; rel < Round.PlayerCount; rel++)
        {
            var seat = (human + rel) % Round.PlayerCount;
            var p = round.Players[seat];
            var text = $"{WindName(round.SeatWind(seat))}{(round.IsDealer(seat) ? " " + Loc.T("(дилер)") : string.Empty)}  {p.Name}  {p.Points}{(p.IsRiichi ? "  " + Loc.T("РИИТИ") : string.Empty)}";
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
        for (var i = 0; i < tiles.Count; i++)
        {
            var dealt = DealStep(i, tiles.Count);
            if (dealt > 0f)
            {
                DrawHandTile(g, round, tiles[i], x, baseY + ((1f - dealt) * 60f), tw, th);
            }

            x += tw + 2f;
        }

        if (draw is { } drawn)
        {
            x += 14f;
            DrawHandTile(g, round, drawn, x, baseY - ((1f - AnimationTracker.EaseOut(_animations.DrawProgress(human, _now))) * 45f), tw, th);
        }

        var meldW = tw * 0.7f;
        var meldH = th * 0.7f;
        var total = MeldRowWidth(me.Melds, meldW);
        DrawMeldRow(g, me.Melds, Width - 16f - total, Height - meldH - 12f, meldW, meldH, _animations.MeldProgress(human, _now));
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
    }

    /// <summary>
    /// Підказка Риити: лише в режимі Риити, коли кістку піднято (перший клік) — яких кісток бракує для перемоги
    /// після її скиду і скільки їх ще в грі (×N). Другий клік скидає кістку, і підказка зникає.
    /// </summary>
    private void DrawWaitPanel(Graphics g, Round round, int human, float th)
    {
        if (!RiichiMode || _controller.State != ControllerState.WaitingForHumanTurn || _selectedId is not { } selectedId)
        {
            return;
        }

        Tile? selected = null;
        foreach (var tile in round.Players[human].Hand)
        {
            if (tile.Id == selectedId)
            {
                selected = tile;
            }
        }

        if (selected is not { } chosen)
        {
            return;
        }

        RefreshHintCache(round);
        if (!_hintTenpai.TryGetValue(chosen.Kind, out var waits))
        {
            return;
        }

        var visible = round.VisibleTileCounts(human);
        var title = Loc.T("Для перемоги потрібно (ще клік — скинути з Риити):");
        const float tileW = 26f;
        const float tileH = 36f;
        const float itemW = 58f;
        const float prefixW = 62f;

        var titleSize = g.MeasureString(title, LabelFont);
        var width = Math.Max(titleSize.Width, prefixW + (waits.Count * itemW)) + 24f;
        var height = 30f + tileH + 14f;
        var x = 16f;
        var y = Height - th - 12f - 14f - height - 8f;

        using (var path = TileRenderer.RoundedRect(new RectangleF(x, y, width, height), 8f))
        using (var back = new SolidBrush(Color.FromArgb(225, 10, 30, 22)))
        {
            g.FillPath(back, path);
        }

        g.DrawString(title, LabelFont, Brushes.White, x + 12f, y + 6f);
        var ix = x + 12f;
        var ry = y + 30f;
        TileRenderer.Draw(g, new RectangleF(ix, ry, tileW, tileH), new Tile(chosen.Kind, 0), outline: Color.Gold);
        g.DrawString("→", InfoFont, Brushes.White, new RectangleF(ix + tileW, ry, prefixW - tileW, tileH), Centered);
        ix += prefixW;

        foreach (var wait in waits)
        {
            var left = Math.Max(0, Tile.CopiesPerKind - visible[wait.Index]);
            TileRenderer.Draw(g, new RectangleF(ix, ry, tileW, tileH), new Tile(wait, 0), dim: left == 0);
            g.DrawString($"×{left}", SmallFont, left == 0 ? Brushes.OrangeRed : Brushes.White,
                new RectangleF(ix + tileW, ry, itemW - tileW, tileH), Centered);
            ix += itemW;
        }
    }

    /// <summary>Скільки (0..1) цієї кістки руки вже «роздано»: кістки з'являються по черзі зліва направо.</summary>
    private float DealStep(int index, int count)
    {
        var progress = _animations.DealProgress(_now);
        if (progress >= 1f)
        {
            return 1f;
        }

        var t = (AnimationTracker.EaseOut(progress) * 1.7f) - ((index / (float)Math.Max(1, count)) * 0.7f);
        return Math.Clamp(t, 0f, 1f);
    }

    /// <summary>Кістка вилітає з боку гравця до своєї клітинки: зсув <paramref name="dy"/> і збільшення на старті.</summary>
    private static RectangleF SlideIn(RectangleF rect, float progress, float dy, float grow)
    {
        var rest = 1f - AnimationTracker.EaseOut(progress);
        if (rest <= 0f)
        {
            return rect;
        }

        var scale = 1f + (grow * rest);
        var w = rect.Width * scale;
        var h = rect.Height * scale;
        return new RectangleF(
            rect.X + ((rect.Width - w) / 2f),
            rect.Y + ((rect.Height - h) / 2f) + (dy * rest),
            w,
            h);
    }

    /// <summary>Великий напис (Риити, Пон, Рон…) біля місця, що діяло; на Риити й перемозі — легкий спалах.</summary>
    private void DrawBanner(Graphics g, int human, float cx, float cy, float scale)
    {
        if (_animations.ActiveBanner(_now) is not { } banner)
        {
            return;
        }

        var p = banner.Progress;
        var rel = (banner.Seat - human + Round.PlayerCount) % Round.PlayerCount;
        var distance = 175f * scale;
        var (px, py) = rel switch
        {
            0 => (cx, cy + distance),
            1 => (cx + distance, cy),
            2 => (cx, cy - distance),
            _ => (cx - distance, cy),
        };

        if (banner.Kind is BannerKind.Riichi or BannerKind.Tsumo or BannerKind.Ron && p < 0.3f)
        {
            using var flash = new SolidBrush(Color.FromArgb((int)(70 * (1f - (p / 0.3f))), 255, 250, 210));
            g.FillRectangle(flash, 0, 0, Width, Height);
        }

        var (text, color) = banner.Kind switch
        {
            BannerKind.Riichi => (Loc.T("Риити"), Color.FromArgb(255, 150, 30)),
            BannerKind.Chi => (Loc.T("Ти"), Color.FromArgb(120, 170, 255)),
            BannerKind.Pon => (Loc.T("Пон"), Color.FromArgb(120, 170, 255)),
            BannerKind.Kan => (Loc.T("Кан"), Color.FromArgb(120, 170, 255)),
            BannerKind.Tsumo => (Loc.T("Цумо"), Color.FromArgb(255, 90, 70)),
            _ => (Loc.T("Рон"), Color.FromArgb(255, 90, 70)),
        };

        var grow = 0.75f + (0.35f * AnimationTracker.EaseOut(Math.Min(1f, p * 3f)));
        var alpha = p < 0.7f ? 255 : (int)(255 * (1f - ((p - 0.7f) / 0.3f)));
        alpha = Math.Clamp(alpha, 0, 255);
        using var font = new Font("Segoe UI", Math.Max(24f, 56f * grow * Math.Max(scale, 0.7f)), FontStyle.Bold, GraphicsUnit.Pixel);
        var rect = new RectangleF(px - 260f, py - 50f, 520f, 100f);
        using var shadow = new SolidBrush(Color.FromArgb(alpha * 3 / 4, 0, 0, 0));
        using var fill = new SolidBrush(Color.FromArgb(alpha, color));
        g.DrawString(text, font, shadow, new RectangleF(rect.X + 3f, rect.Y + 3f, rect.Width, rect.Height), Centered);
        g.DrawString(text, font, fill, rect, Centered);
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
        g.DrawString(Loc.T("Конфлікт Рон: {0:0.0} с", left.TotalSeconds), SmallFont, Brushes.White,
            new RectangleF(rect.X, rect.Bottom + 2f, rect.Width, 18f), Centered);
    }
}
