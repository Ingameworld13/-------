using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Головне меню: нова гра, налаштування, вихід.</summary>
public sealed class MainMenuForm : Form
{
    private UserSettings _settings;

    public MainMenuForm(UserSettings settings)
    {
        _settings = settings;
        Text = "Іпацу — маджонг";
        ClientSize = new Size(360, 410);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(24, 54, 40);

        var title = new Label
        {
            Text = "ІПАЦУ",
            ForeColor = Color.Gold,
            Font = new Font("Segoe UI", 30, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Top,
            Height = 110,
        };

        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(70, 10, 0, 0),
        };
        panel.Controls.Add(MakeButton("Нова гра", (_, _) => NewGame()));
        panel.Controls.Add(MakeButton("Налаштування", (_, _) => OpenSettings()));
        panel.Controls.Add(MakeButton("Правила", (_, _) => ShowRules()));
        panel.Controls.Add(MakeButton("Вихід", (_, _) => Close()));

        Controls.Add(panel);
        Controls.Add(title);
    }

    private static Button MakeButton(string text, EventHandler onClick)
    {
        var button = new Button
        {
            Text = text,
            Width = 220,
            Height = 48,
            Margin = new Padding(0, 0, 0, 14),
            Font = new Font("Segoe UI", 13),
            BackColor = Color.FromArgb(240, 232, 205),
            FlatStyle = FlatStyle.Flat,
        };
        button.Click += onClick;
        return button;
    }

    private void ShowRules()
    {
        using var form = new RulesForm();
        form.ShowDialog(this);
    }

    private void OpenSettings()
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            _settings = form.Result;
            try
            {
                _settings.Save();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, $"Не вдалося зберегти налаштування: {ex.Message}", Text);
            }
        }
    }

    private void NewGame()
    {
        Hide();
        using (var table = new TableForm(_settings))
        {
            table.ShowDialog(this);
        }

        Show();
    }
}
