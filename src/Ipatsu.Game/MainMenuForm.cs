using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Головне меню: нова гра, налаштування, правила, вихід.</summary>
public sealed class MainMenuForm : Form
{
    private readonly SecretCode _secretCode = new(new[] { "Y", "A", "K", "U", "Z", "A" });
    private UserSettings _settings;
    private bool _secretArmed;
    private Label? _title;

    public MainMenuForm(UserSettings settings)
    {
        _settings = settings;
        ClientSize = new Size(360, 410);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = Color.FromArgb(24, 54, 40);
        KeyPreview = true;
        KeyDown += OnSecretKey;
        BuildUi();
    }

    /// <summary>Будує вміст меню заново (потрібно після зміни мови).</summary>
    private void BuildUi()
    {
        Controls.Clear();
        Text = Loc.T("Іпацу — маджонг");

        var title = new Label
        {
            Name = "title",
            Text = Loc.T("ІПАЦУ"),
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
        panel.Controls.Add(MakeButton(Loc.T("Нова гра"), (_, _) => NewGame()));
        panel.Controls.Add(MakeButton(Loc.T("Налаштування"), (_, _) => OpenSettings()));
        panel.Controls.Add(MakeButton(Loc.T("Правила"), (_, _) => ShowRules()));
        panel.Controls.Add(MakeButton(Loc.T("Вихід"), (_, _) => Close()));

        Controls.Add(panel);
        Controls.Add(title);
        _title = title;
        ShowSecretState();
    }

    /// <summary>Пасхалка: ввід Y-A-K-U-Z-A у меню; заголовок ледь червоніє, доки не натиснуто «Нова гра».</summary>
    private void OnSecretKey(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode is Keys.ShiftKey or Keys.ControlKey or Keys.Menu or Keys.LWin or Keys.RWin or Keys.CapsLock)
        {
            return;
        }

        if (_secretCode.Push(e.KeyCode.ToString()))
        {
            _secretArmed = true;
            _secretCode.Reset();
            ShowSecretState();
        }
    }

    private void ShowSecretState()
    {
        if (_title is not null)
        {
            _title.ForeColor = _secretArmed ? Color.FromArgb(220, 60, 60) : Color.Gold;
        }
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
        if (form.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        var languageChanged = form.Result.Language != _settings.Language;
        _settings = form.Result;
        Loc.Current = _settings.Language;
        if (languageChanged)
        {
            BuildUi();
        }

        try
        {
            _settings.Save();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, Loc.T("Не вдалося зберегти налаштування: {0}", ex.Message), Text);
        }
    }

    private void NewGame()
    {
        var thirteenOrphans = _secretArmed;
        _secretArmed = false;
        ShowSecretState();

        Hide();
        using (var table = new TableForm(_settings, thirteenOrphans))
        {
            table.ShowDialog(this);
        }

        Show();
    }
}