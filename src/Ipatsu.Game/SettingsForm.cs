using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Налаштування: мова, режим, куітан, акадора, складність та швидкість ботів, гучність.</summary>
public sealed class SettingsForm : Form
{
    private readonly ComboBox _language = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly ComboBox _level = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly CheckBox _kuitan = new() { Text = Loc.T("Куітан (прості з відкритою рукою)"), AutoSize = true };
    private readonly CheckBox _redFives = new() { Text = Loc.T("Акадора (червоні п'ятірки)"), AutoSize = true };
    private readonly CheckBox _animations = new() { Text = Loc.T("Анімації"), AutoSize = true };
    private readonly TrackBar _botDelay = new() { Minimum = 0, Maximum = UserSettings.MaxBotDelayMs, TickFrequency = 250, SmallChange = 50, LargeChange = 250, Width = 260 };
    private readonly TrackBar _volume = new() { Minimum = 0, Maximum = 100, TickFrequency = 10, SmallChange = 5, LargeChange = 10, Width = 260 };
    private readonly Label _botDelayValue = new() { AutoSize = true };
    private readonly Label _volumeValue = new() { AutoSize = true };

    public SettingsForm(UserSettings current)
    {
        Result = current;
        Text = Loc.T("Налаштування");
        ClientSize = new Size(420, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        // Назви мов пишуться рідними мовами й не перекладаються.
        _language.Items.Add("Українська");
        _language.Items.Add("English");
        _language.SelectedIndex = current.Language == Language.English ? 1 : 0;
        _mode.Items.Add(Loc.T("Тонсен (4 раунди)"));
        _mode.Items.Add(Loc.T("Ханчан (8 раундів)"));
        _mode.SelectedIndex = current.Mode == GameMode.Hanchan ? 1 : 0;
        foreach (var level in Enum.GetValues<BotLevel>())
        {
            _level.Items.Add(BotFactory.DisplayName(level));
        }

        _level.SelectedIndex = Math.Clamp((int)current.BotLevel, 0, _level.Items.Count - 1);
        _kuitan.Checked = current.Kuitan;
        _redFives.Checked = current.RedFives;
        _animations.Checked = current.Animations;
        _botDelay.Value = Math.Clamp(current.BotDelayMs, 0, UserSettings.MaxBotDelayMs);
        _volume.Value = Math.Clamp(current.Volume, 0, 100);
        _botDelay.ValueChanged += (_, _) => UpdateLabels();
        _volume.ValueChanged += (_, _) => UpdateLabels();
        UpdateLabels();

        var ok = new Button { Text = Loc.T("Зберегти"), DialogResult = DialogResult.OK, Width = 100 };
        var cancel = new Button { Text = Loc.T("Скасувати"), DialogResult = DialogResult.Cancel, Width = 100 };
        ok.Click += (_, _) => Result = Collect();
        AcceptButton = ok;
        CancelButton = cancel;

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(20),
        };
        layout.Controls.Add(new Label { Text = Loc.T("Мова"), AutoSize = true });
        layout.Controls.Add(_language);
        layout.Controls.Add(new Label { Text = Loc.T("Режим гри"), AutoSize = true, Margin = new Padding(3, 14, 3, 0) });
        layout.Controls.Add(_mode);
        layout.Controls.Add(new Label { Text = " ", AutoSize = true });
        layout.Controls.Add(_kuitan);
        layout.Controls.Add(_redFives);
        layout.Controls.Add(_animations);
        layout.Controls.Add(new Label { Text = Loc.T("Складність ботів"), AutoSize = true, Margin = new Padding(3, 14, 3, 0) });
        layout.Controls.Add(_level);
        layout.Controls.Add(new Label { Text = Loc.T("Пауза між діями ботів"), AutoSize = true, Margin = new Padding(3, 14, 3, 0) });
        layout.Controls.Add(_botDelay);
        layout.Controls.Add(_botDelayValue);
        layout.Controls.Add(new Label { Text = Loc.T("Гучність"), AutoSize = true, Margin = new Padding(3, 10, 3, 0) });
        layout.Controls.Add(_volume);
        layout.Controls.Add(_volumeValue);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            Height = 50,
            Padding = new Padding(10),
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);

        Controls.Add(layout);
        Controls.Add(buttons);
    }

    /// <summary>Налаштування після закриття з «Зберегти» (інакше — початкові).</summary>
    public UserSettings Result { get; private set; }

    private UserSettings Collect() => Result with
    {
        Language = _language.SelectedIndex == 1 ? Language.English : Language.Uk,
        Mode = _mode.SelectedIndex == 1 ? GameMode.Hanchan : GameMode.Tonsen,
        BotLevel = (BotLevel)_level.SelectedIndex,
        Kuitan = _kuitan.Checked,
        RedFives = _redFives.Checked,
        Animations = _animations.Checked,
        BotDelayMs = _botDelay.Value,
        Volume = _volume.Value,
    };

    private void UpdateLabels()
    {
        _botDelayValue.Text = _botDelay.Value == 0 ? Loc.T("миттєво") : Loc.T("{0} мс", _botDelay.Value);
        _volumeValue.Text = $"{_volume.Value}%";
    }
}