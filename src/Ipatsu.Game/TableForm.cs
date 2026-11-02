using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>
/// Д3. Каркас вікна столу: шапка раунду, таблиця гравців, дора, лог подій, керування раундами.
/// Поки що всі чотири місця грають боти (режим спостерігача); малювання кісток і керування людиною — Д4.
/// </summary>
public sealed class TableForm : Form
{
    private const int TickMs = 50;

    private readonly UserSettings _settings;
    private readonly GameController _controller;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = TickMs };
    private readonly Label _header = new() { Dock = DockStyle.Top, Height = 36, Font = new Font("Segoe UI", 12, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _dora = new() { Dock = DockStyle.Top, Height = 28, Font = new Font("Segoe UI", 11) };
    private readonly ListView _players = new() { Dock = DockStyle.Top, Height = 130, View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.Nonclickable };
    private readonly ListBox _log = new() { Dock = DockStyle.Fill, Font = new Font("Consolas", 10), HorizontalScrollbar = true };
    private readonly Label _status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Button _next = new() { Text = "Наступний раунд", Width = 160, Height = 32, Visible = false };
    private readonly Button _menu = new() { Text = "У меню", Width = 100, Height = 32 };
    private int _sinceStepMs;

    public TableForm(UserSettings settings)
    {
        _settings = settings;
        _controller = new GameController(new Match(settings.ToGameSettings()), autoplayHuman: true);
        _controller.EventRaised += OnGameEvent;

        Text = "Іпацу — стіл";
        ClientSize = new Size(760, 600);
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(240, 245, 240);

        foreach (var (title, width) in new[] { ("Місце", 60), ("Гравець", 140), ("Вітер", 80), ("Очки", 90), ("Стан", 260) })
        {
            _players.Columns.Add(title, width);
        }

        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            _players.Items.Add(new ListViewItem(new string[5]));
        }

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(6), FlowDirection = FlowDirection.RightToLeft };
        bottom.Controls.Add(_menu);
        bottom.Controls.Add(_next);
        _status.Parent = null;

        var statusPanel = new Panel { Dock = DockStyle.Bottom, Height = 28 };
        statusPanel.Controls.Add(_status);

        Controls.Add(_log);
        Controls.Add(statusPanel);
        Controls.Add(bottom);
        Controls.Add(_players);
        Controls.Add(_dora);
        Controls.Add(_header);

        _next.Click += (_, _) => StartNextRound();
        _menu.Click += (_, _) => Close();
        _timer.Tick += (_, _) => OnTick();
        Shown += (_, _) => StartNextRound();
        FormClosed += (_, _) => _timer.Dispose();
    }

    private void StartNextRound()
    {
        _next.Visible = false;
        _log.Items.Clear();
        _sinceStepMs = 0;
        _controller.StartNextRound();
        _timer.Start();
        RefreshView();
    }

    private void OnTick()
    {
        switch (_controller.State)
        {
            case ControllerState.Running:
                _sinceStepMs += TickMs;
                if (_settings.BotDelayMs == 0)
                {
                    // Миттєвий режим: до 30 кроків за тік, щоб не гальмувати вікно.
                    for (var i = 0; i < 30 && _controller.State == ControllerState.Running; i++)
                    {
                        _controller.Step();
                    }
                }
                else if (_sinceStepMs >= _settings.BotDelayMs)
                {
                    _sinceStepMs = 0;
                    _controller.Step();
                }

                break;
            case ControllerState.WaitingForHumanReaction:
                _controller.Tick(TimeSpan.FromMilliseconds(TickMs));
                break;
            case ControllerState.RoundEnded:
                _timer.Stop();
                _next.Visible = true;
                break;
            case ControllerState.MatchEnded:
                _timer.Stop();
                break;
        }

        RefreshView();
    }

    private void RefreshView()
    {
        var round = _controller.Round;
        var match = _controller.Match;
        if (round is null)
        {
            return;
        }

        _header.Text = $"Вітер раунду: {WindName(round.RoundWind)}   Дилер: {match.Players[round.DealerSeat].Name}   " +
                       $"Стіна: {round.Wall.RemainingLive}   Ставки Риити: {round.RiichiSticks}";
        _dora.Text = "Дора-індикатори: " + string.Join(" ", round.Wall.DoraIndicators.Select(t => t.ToString()));

        for (var seat = 0; seat < Round.PlayerCount; seat++)
        {
            var p = round.Players[seat];
            var item = _players.Items[seat];
            item.SubItems[0].Text = seat.ToString();
            item.SubItems[1].Text = p.Name;
            item.SubItems[2].Text = WindName(round.SeatWind(seat));
            item.SubItems[3].Text = p.Points.ToString();
            item.SubItems[4].Text = string.Join(", ", new[]
            {
                p.IsRiichi ? "Риити" : null,
                p.IsHandClosed ? null : "відкрита рука",
                seat == round.CurrentSeat && !round.IsEnded ? "ходить" : null,
            }.Where(s => s is not null));
        }

        _status.Text = _controller.State switch
        {
            ControllerState.WaitingForHumanTurn => "Ваш хід (керування людиною — в Д4).",
            ControllerState.WaitingForHumanReaction => $"Реакція на скид (залишилось {_controller.RonTimeLeft?.TotalSeconds:0.0} с).",
            ControllerState.RoundEnded => "Раунд завершено.",
            ControllerState.MatchEnded => $"Партію завершено: {match.EndReason}.",
            _ => "Гра триває…",
        };
    }

    private void OnGameEvent(GameEvent e)
    {
        var round = _controller.Round!;
        var who = e.Seat >= 0 ? round.Players[e.Seat].Name : string.Empty;
        var text = e.Type switch
        {
            GameEventType.RoundStarted => $"— Новий раунд, дилер: {round.Players[e.Seat].Name}",
            GameEventType.Drew => $"{who} бере {e.Tile}",
            GameEventType.Discarded => $"{who} скидає {e.Tile}{(e.Riichi ? " (Риити!)" : string.Empty)}",
            GameEventType.Called => $"{who}: {DescribeMeld(e.Meld!)}",
            GameEventType.ClosedKan => $"{who}: закритий {DescribeMeld(e.Meld!)}",
            GameEventType.AddedKan => $"{who}: {DescribeMeld(e.Meld!)} (з Пона)",
            GameEventType.RoundEnded => DescribeResult(round, e.Result!),
            GameEventType.MatchEnded => "=== Кінець партії ===",
            _ => e.Type.ToString(),
        };

        _log.Items.Add(text);
        _log.TopIndex = Math.Max(0, _log.Items.Count - 1);
    }

    private static string DescribeMeld(Meld meld) =>
        $"{meld.Kind} {string.Join(string.Empty, meld.Tiles.Select(t => t.ToString()))}";

    private static string DescribeResult(Round round, RoundResult result)
    {
        if (result.Outcome == RoundOutcome.ExhaustiveDraw)
        {
            return "Нічия (кістки закінчились)";
        }

        var winner = round.Players[result.WinnerSeat!.Value].Name;
        var how = result.FromSeat is { } from ? $"Рон на {round.Players[from].Name}" : "Цумо";
        var score = result.Score;
        var yaku = score is null ? string.Empty : $": {string.Join(", ", score.Yaku.Select(y => y.Name))} — {score.Han} хан {score.Fu} фу";
        return $"{winner}: {how}{yaku}";
    }

    private static string WindName(TileKind wind) =>
        wind == TileKind.East ? "Схід" : wind == TileKind.South ? "Південь" : wind == TileKind.West ? "Захід" : "Північ";
}
