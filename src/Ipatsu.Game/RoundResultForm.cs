using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Смужка кісток для діалогів результатів (виграшна рука, дора, ура-дора).</summary>
internal sealed class TileStrip : Control
{
    internal sealed record Item(Tile? Tile, bool FaceDown = false, bool Highlight = false, float GapBefore = 0f);

    private readonly float _tileW;
    private readonly float _tileH;
    private List<Item> _items = new();

    public TileStrip(float tileWidth)
    {
        _tileW = tileWidth;
        _tileH = tileWidth * 1.4f;
        DoubleBuffered = true;
        Height = (int)_tileH + 10;
        BackColor = Color.FromArgb(30, 94, 64);
    }

    public void SetItems(IEnumerable<Item> items)
    {
        _items = items.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var x = 6f;
        foreach (var item in _items)
        {
            x += item.GapBefore;
            TileRenderer.Draw(e.Graphics, new RectangleF(x, 5f, _tileW, _tileH), item.Tile,
                faceDown: item.FaceDown, outline: item.Highlight ? Color.Gold : null);
            x += _tileW + 2f;
        }
    }
}

/// <summary>Д5. Екран результатів раунду: рука переможця, яку, хани/фу, зміни очок.</summary>
public sealed class RoundResultForm : Form
{
    private const int ContentWidth = 640;

    public RoundResultForm(Match match, Round round, RoundResult result)
    {
        Text = Loc.T("Результат раунду");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.Dpi;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(12),
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };

        flow.Controls.Add(new Label
        {
            Text = ResultFormatter.Headline(match.Players, result),
            Font = new Font("Segoe UI", 15, FontStyle.Bold),
            AutoSize = true,
            MaximumSize = new Size(ContentWidth, 0),
            Margin = new Padding(0, 0, 0, 8),
        });

        if (result is { Outcome: RoundOutcome.Win, WinnerSeat: { } winnerSeat })
        {
            AddWinDetails(flow, round, result, round.Players[winnerSeat]);
        }

        AddPointsTable(flow, match, result);

        var ok = new Button { Text = Loc.T("Далі"), Width = 120, Height = 34, DialogResult = DialogResult.OK, Margin = new Padding(0, 10, 0, 0) };
        flow.Controls.Add(ok);
        AcceptButton = ok;
        CancelButton = ok;

        Controls.Add(flow);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
    }

    private static void AddWinDetails(FlowLayoutPanel flow, Round round, RoundResult result, Player winner)
    {
        var hand = new TileStrip(34f) { Width = ContentWidth, Margin = new Padding(0, 0, 0, 6) };
        hand.SetItems(BuildHandItems(winner, result.WinningTile));
        flow.Controls.Add(hand);

        flow.Controls.Add(SmallLabel(Loc.T("Індикатори дори")));
        var dora = new TileStrip(26f) { Width = ContentWidth, Margin = new Padding(0, 0, 0, 4) };
        dora.SetItems(round.Wall.DoraIndicators.Select(t => new TileStrip.Item(t)));
        flow.Controls.Add(dora);

        if (winner.IsRiichi)
        {
            flow.Controls.Add(SmallLabel(Loc.T("Індикатори ура-дори")));
            var ura = new TileStrip(26f) { Width = ContentWidth, Margin = new Padding(0, 0, 0, 4) };
            ura.SetItems(round.Wall.UraDoraIndicators.Select(t => new TileStrip.Item(t)));
            flow.Controls.Add(ura);
        }

        if (result.Score is not { } score)
        {
            return;
        }

        var rows = ResultFormatter.YakuRows(score);
        var yaku = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            HeaderStyle = ColumnHeaderStyle.None,
            Width = ContentWidth,
            Height = Math.Min(240, 12 + (rows.Count * 22)),
            Margin = new Padding(0, 6, 0, 4),
        };
        yaku.Columns.Add(Loc.T("Яку"), 400);
        yaku.Columns.Add(Loc.T("Хани"), 200);
        foreach (var (name, han) in rows)
        {
            yaku.Items.Add(new ListViewItem(new[] { name, han }));
        }

        flow.Controls.Add(yaku);
        flow.Controls.Add(new Label
        {
            Text = ResultFormatter.ScoreLine(score),
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 2, 0, 8),
        });
    }

    private static IEnumerable<TileStrip.Item> BuildHandItems(Player winner, Tile? winningTile)
    {
        var tiles = winner.Hand.ToList();
        if (winningTile is { } win)
        {
            var index = tiles.FindIndex(t => t.Id == win.Id);
            if (index >= 0)
            {
                tiles.RemoveAt(index);
            }
        }

        foreach (var tile in tiles)
        {
            yield return new TileStrip.Item(tile);
        }

        if (winningTile is { } winTile)
        {
            yield return new TileStrip.Item(winTile, Highlight: true, GapBefore: 12f);
        }

        foreach (var meld in winner.Melds)
        {
            for (var i = 0; i < meld.Tiles.Count; i++)
            {
                var closedKanBack = !meld.IsOpen && meld.Kind == MeldKind.Kan && (i == 0 || i == meld.Tiles.Count - 1);
                yield return new TileStrip.Item(meld.Tiles[i], FaceDown: closedKanBack, GapBefore: i == 0 ? 12f : 0f);
            }
        }
    }

    private static void AddPointsTable(FlowLayoutPanel flow, Match match, RoundResult result)
    {
        var deltas = result.PointDeltas ?? new[] { 0, 0, 0, 0 };
        var list = new ListView
        {
            View = View.Details,
            FullRowSelect = true,
            Width = ContentWidth,
            Height = 12 + (5 * 22),
            Margin = new Padding(0, 4, 0, 0),
        };
        list.Columns.Add(Loc.T("Гравець"), 260);
        list.Columns.Add(Loc.T("Було"), 110, HorizontalAlignment.Right);
        list.Columns.Add(Loc.T("Зміна"), 110, HorizontalAlignment.Right);
        list.Columns.Add(Loc.T("Стало"), 110, HorizontalAlignment.Right);
        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            var player = match.Players[seat];
            var item = new ListViewItem(new[]
            {
                player.Name,
                (player.Points - deltas[seat]).ToString(),
                ResultFormatter.SignedPoints(deltas[seat]),
                player.Points.ToString(),
            });
            if (seat == result.WinnerSeat)
            {
                item.Font = new Font(list.Font, FontStyle.Bold);
            }

            list.Items.Add(item);
        }

        flow.Controls.Add(list);
    }

    private static Label SmallLabel(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Margin = new Padding(0, 4, 0, 0),
    };
}
