using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>Налаштування: режим, куітан, акадора, складність та швидкість ботів, гучність.</summary>
public sealed class SettingsForm : Form
{
    private readonly ComboBox _mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly ComboBox _level = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly CheckBox _kuitan = new() { Text = "Куітан (прості з відкритою рукою)", AutoSize = true };
    private readonly CheckBox _redFives = new() { Text = "Акадора (червоні п'ятірки)", AutoSize = true };
    private readonly TrackBar _botDelay = new() { Minimum = 0, Maximum = UserSettings.MaxBotDelayMs, TickFrequency = 250, SmallChange = 50, LargeChange = 250, Width = 260 };
    private readonly TrackBar _volume = new() { Minimum = 0, Maximum = 100, TickFrequency = 10, SmallChange = 5, LargeChange = 10, Width = 260 };
    private readonly Label _botDelayValue = new() { AutoSize = true };
    private readonly Label _volumeValue = new() { AutoSize = true };

    public SettingsForm(UserSettings current)
    {
        Result = current;
        Text = "Налаштування";
        ClientSize = new Size(420, 470);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        _mode.Items.Add("Тонсен (4 раунди)");
        _mode.Items.Add("Ханчан (8 раундів)");
        _mode.SelectedIndex = current.Mode == GameMode.Hanchan ? 1 : 0;
        foreach (var level in Enum.GetValues<BotLevel>())
        {
            _level.Items.Add(BotFactory.DisplayName(level));
        }

        _level.SelectedIndex = Math.Clamp((int)current.BotLevel, 0, _level.Items.Count - 1);
        _kuitan.Checked = current.Kuitan;
        _redFives.Checked = current.RedFives;
        _botDelay.Value = Math.Clamp(current.BotDelayMs, 0, UserSettings.MaxBotDelayMs);
        _volume.Value = Math.Clamp(current.Volume, 0, 100);
        _botDelay.ValueChanged += (_, _) => UpdateLabels();
        _volume.ValueChanged += (_, _) => UpdateLabels();
        UpdateLabels();

        var ok = new Button { Text = "Зберегти", DialogResult = DialogResult.OK, Width = 100 };
        var cancel = new Button { Text = "Скасувати", DialogResult = DialogResult.Cancel, Width = 100 };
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
        layout.Controls.Add(new Label { Text = "Режим гри", AutoSize = true });
        layout.Controls.Add(_mode);
        layout.Controls.Add(new Label { Text = " ", AutoSize = true });
        layout.Controls.Add(_kuitan);
        layout.Controls.Add(_redFives);
        layout.Controls.Add(new Label { Text = "Складність ботів", AutoSize = true, Margin = new Padding(3, 14, 3, 0) });
        layout.Controls.Add(_level);
        layout.Controls.Add(new Label { Text = "Пауза між діями ботів", AutoSize = true, Margin = new Padding(3, 14, 3, 0) });
        layout.Controls.Add(_botDelay);
        layout.Controls.Add(_botDelayValue);
        layout.Controls.Add(new Label { Text = "Гучність", AutoSize = true, Margin = new Padding(3, 10, 3, 0) });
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
        Mode = _mode.SelectedIndex == 1 ? GameMode.Hanchan : GameMode.Tonsen,
        BotLevel = (BotLevel)_level.SelectedIndex,
        Kuitan = _kuitan.Checked,
        RedFives = _redFives.Checked,
        BotDelayMs = _botDelay.Value,
        Volume = _volume.Value,
    };

    private void UpdateLabels()
    {
        _botDelayValue.Text = _botDelay.Value == 0 ? "миттєво" : $"{_botDelay.Value} мс";
        _volumeValue.Text = $"{_volume.Value}%";
    }
}
