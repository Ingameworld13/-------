using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Д5. Підсумки партії: місця за очками й причина завершення.</summary>
public sealed class MatchResultForm : Form
{
    public MatchResultForm(Match match)
    {
        Text = Loc.T("Підсумки партії");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        ClientSize = new Size(480, 300);

        var title = new Label
        {
            Text = Loc.T("Партію завершено"),
            Font = new Font("Segoe UI", 16, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(10, 8, 0, 0),
        };
        var reason = new Label
        {
            Text = ResultFormatter.MatchEndReasonText(match.EndReason),
            Dock = DockStyle.Top,
            Height = 26,
            Padding = new Padding(12, 0, 0, 0),
        };

        var list = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            Font = new Font("Segoe UI", 12),
        };
        list.Columns.Add(Loc.T("Місце"), 80);
        list.Columns.Add(Loc.T("Гравець"), 220);
        list.Columns.Add(Loc.T("Очки"), 120, HorizontalAlignment.Right);
        var place = 1;
        foreach (var player in ResultFormatter.Standings(match.Players))
        {
            var item = new ListViewItem(new[] { place.ToString(), player.Name, player.Points.ToString() });
            if (player.IsHuman)
            {
                item.Font = new Font(list.Font, FontStyle.Bold);
            }

            list.Items.Add(item);
            place++;
        }

        var ok = new Button { Text = Loc.T("До столу"), Width = 120, Height = 34, DialogResult = DialogResult.OK };
        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        bottom.Controls.Add(ok);
        AcceptButton = ok;
        CancelButton = ok;

        Controls.Add(list);
        Controls.Add(bottom);
        Controls.Add(reason);
        Controls.Add(title);
    }
}
