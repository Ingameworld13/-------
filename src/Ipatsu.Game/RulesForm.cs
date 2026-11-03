using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>
/// Екран правил: розділи правил і довідник яку з прикладами рук та поясненнями.
/// Текст бере з <see cref="RulesContent"/>, приклади там само перевіряються тестами через <see cref="ScoreCalculator"/>.
/// </summary>
public sealed class RulesForm : Form
{
    private const float ExampleTileWidth = 34f;

    private readonly TreeView _tree = new()
    {
        Dock = DockStyle.Left,
        Width = 340,
        Font = new Font("Segoe UI", 10.5f),
        BackColor = Color.FromArgb(240, 232, 205),
        HideSelection = false,
        ShowLines = false,
    };

    private readonly Label _title = new()
    {
        Dock = DockStyle.Top,
        Height = 46,
        Font = new Font("Segoe UI", 16, FontStyle.Bold),
        ForeColor = Color.Gold,
        TextAlign = ContentAlignment.MiddleLeft,
    };

    private readonly Label _cost = new()
    {
        Dock = DockStyle.Top,
        Height = 30,
        Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
        ForeColor = Color.FromArgb(240, 232, 205),
        TextAlign = ContentAlignment.MiddleLeft,
    };

    private readonly Label _caption = new()
    {
        Dock = DockStyle.Top,
        Height = 28,
        Font = new Font("Segoe UI", 10.5f, FontStyle.Italic),
        ForeColor = Color.FromArgb(200, 215, 200),
        TextAlign = ContentAlignment.BottomLeft,
    };

    private readonly TileStrip _strip = new(ExampleTileWidth) { Dock = DockStyle.Top };

    private readonly Label _note = new()
    {
        Dock = DockStyle.Top,
        Height = 26,
        Font = new Font("Segoe UI", 9f),
        ForeColor = Color.FromArgb(170, 190, 170),
        TextAlign = ContentAlignment.MiddleLeft,
        Text = Loc.T("Виграшна кістка виділена золотом. У закритому Кані крайні кістки лежать сорочкою вгору."),
    };

    private readonly TextBox _body = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Segoe UI", 11.5f),
        BackColor = Color.FromArgb(240, 232, 205),
        BorderStyle = BorderStyle.None,
        TabStop = false,
    };

    public RulesForm()
    {
        Text = Loc.T("Правила гри");
        ClientSize = new Size(1120, 680);
        MinimumSize = new Size(860, 560);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(24, 54, 40);
        KeyPreview = true;

        var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(18, 8, 18, 14) };
        content.Controls.Add(_body);
        content.Controls.Add(_note);
        content.Controls.Add(_strip);
        content.Controls.Add(_caption);
        content.Controls.Add(_cost);
        content.Controls.Add(_title);

        Controls.Add(content);
        Controls.Add(_tree);

        BuildTree();
        _tree.AfterSelect += (_, e) => Show(e.Node?.Tag);
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };

        _tree.SelectedNode = _tree.Nodes[0].Nodes[0];
    }

    private void BuildTree()
    {
        var rules = new TreeNode(Loc.T("ПРАВИЛА ГРИ")) { ForeColor = Color.FromArgb(24, 54, 40) };
        foreach (var section in RulesContent.Sections)
        {
            rules.Nodes.Add(new TreeNode(section.Title) { Tag = section });
        }

        var yaku = new TreeNode(Loc.T("КОМБІНАЦІЇ (ЯКУ)")) { ForeColor = Color.FromArgb(24, 54, 40) };
        foreach (var category in RulesContent.Categories)
        {
            var group = new TreeNode(category) { ForeColor = Color.FromArgb(90, 70, 20) };
            foreach (var guide in RulesContent.Yaku.Where(g => g.Category == category))
            {
                group.Nodes.Add(new TreeNode(guide.Title) { Tag = guide });
            }

            yaku.Nodes.Add(group);
        }

        _tree.Nodes.Add(rules);
        _tree.Nodes.Add(yaku);
        rules.Expand();
        yaku.Expand();
    }

    private void Show(object? tag)
    {
        switch (tag)
        {
            case RuleSection section:
                SetExampleVisible(false);
                _title.Text = section.Title;
                _body.Text = Windows(section.Body);
                break;
            case YakuGuide guide:
                SetExampleVisible(true);
                _title.Text = guide.Title;
                _cost.Text = Loc.T("Вартість: {0}", guide.CostText);
                _caption.Text = Caption(guide.Example);
                _strip.SetItems(ExampleItems(guide.Example));
                _body.Text = Windows(guide.Description);
                break;
        }
    }

    private void SetExampleVisible(bool visible)
    {
        _cost.Visible = visible;
        _caption.Visible = visible;
        _strip.Visible = visible;
        _note.Visible = visible;
        if (!visible)
        {
            _cost.Text = string.Empty;
        }
    }

    private static string Windows(string text) => text.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);

    private static string Caption(ExampleHand example)
    {
        var how = example.IsTsumo ? Loc.T("цумо") : Loc.T("Рон");
        var extra = example.Situation switch
        {
            ExampleSituation.Riichi => Loc.T(", Риити оголошено"),
            ExampleSituation.Ippatsu => Loc.T(", Риити оголошено, виграш у перше коло"),
            ExampleSituation.DoubleRiichi => Loc.T(", Риити на першому ході"),
            ExampleSituation.Haitei => Loc.T(", остання кістка стіни"),
            ExampleSituation.Houtei => Loc.T(", останній скид раунду"),
            ExampleSituation.Rinshan => Loc.T(", кістка після Кану"),
            ExampleSituation.Tenhou => Loc.T(", ви дилер, початкова рука"),
            ExampleSituation.Chiihou => Loc.T(", перший добір"),
            _ => string.Empty,
        };
        return Loc.T("Приклад виграшної руки ({0}{1}):", how, extra);
    }

    private static IEnumerable<TileStrip.Item> ExampleItems(ExampleHand example)
    {
        var (concealed, melds) = example.Build();
        var winning = example.WinningTile;

        foreach (var tile in concealed.Where(t => t.Id != winning.Id).OrderBy(t => t.Kind.Index))
        {
            yield return new TileStrip.Item(tile);
        }

        yield return new TileStrip.Item(winning, Highlight: true, GapBefore: 12f);

        foreach (var meld in melds)
        {
            for (var i = 0; i < meld.Tiles.Count; i++)
            {
                var hidden = !meld.IsOpen && (i == 0 || i == meld.Tiles.Count - 1);
                yield return new TileStrip.Item(meld.Tiles[i], FaceDown: hidden, GapBefore: i == 0 ? 14f : 0f);
            }
        }
    }
}
