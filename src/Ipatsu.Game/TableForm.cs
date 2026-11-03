using Ipatsu.Core;

namespace Ipatsu.Game;

/// <summary>
/// Д4. Вікно столу: полотно з кістками, кнопки дій (Цумо, Рон, Риити, Кан, Пон, Ти, Пас), лог подій.
/// Людина грає на місці <see cref="GameController.HumanSeat"/>, інші три місця — боти.
/// Гарячі клавіші: Пробіл — Пас, Enter — Цумо/Рон, Esc — скасувати вибір.
/// </summary>
public sealed class TableForm : Form
{
    private const int TickMs = 50;

    private readonly UserSettings _settings;
    private readonly GameController _controller;
    private readonly TableCanvas _canvas;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = TickMs };
    private readonly ListBox _log = new() { Dock = DockStyle.Bottom, Height = 96, Font = new Font("Consolas", 9), HorizontalScrollbar = true };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };

    private readonly Button _tsumo = ActionButton("Цумо", Color.FromArgb(190, 40, 40));
    private readonly Button _ron = ActionButton("Рон", Color.FromArgb(190, 40, 40));
    private readonly Button _riichi = ActionButton("Риити", Color.FromArgb(200, 110, 20));
    private readonly Button _kan = ActionButton("Кан", Color.FromArgb(60, 90, 160));
    private readonly Button _pon = ActionButton("Пон", Color.FromArgb(60, 90, 160));
    private readonly Button _chi = ActionButton("Ти", Color.FromArgb(60, 90, 160));
    private readonly Button _pass = ActionButton("Пас", Color.FromArgb(90, 90, 90));
    private readonly Button _next = new() { Text = "Наступний раунд", Width = 160, Height = 38, Visible = false };
    private readonly Button _menu = new() { Text = "У меню", Width = 100, Height = 38 };

    private string _actionSignature = string.Empty;
    private int _sinceStepMs;
    private bool _resultShown;

    public TableForm(UserSettings settings)
    {
        _settings = settings;
        _controller = new GameController(new Match(settings.ToGameSettings()), _ => BotFactory.Create(settings.BotLevel));
        _controller.EventRaised += OnGameEvent;
        _canvas = new TableCanvas(_controller) { Dock = DockStyle.Fill };

        Text = "Іпацу — стіл";
        ClientSize = new Size(1180, 880);
        MinimumSize = new Size(960, 720);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6, 4, 0, 0), WrapContents = false };
        actions.Controls.AddRange(new Control[] { _tsumo, _ron, _riichi, _kan, _pon, _chi, _pass });

        var right = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 290, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 4, 6, 0) };
        right.Controls.Add(_menu);
        right.Controls.Add(_next);

        var actionBar = new Panel { Dock = DockStyle.Bottom, Height = 48 };
        actionBar.Controls.Add(actions);
        actionBar.Controls.Add(right);

        Controls.Add(_canvas);
        Controls.Add(actionBar);
        Controls.Add(_status);
        Controls.Add(_log);

        _canvas.TileChosen += OnTileChosen;
        _tsumo.Click += (_, _) => TryAct(() => _controller.HumanTsumo());
        _ron.Click += (_, _) => TryAct(() => _controller.HumanReact(Reaction.Ron));
        _pon.Click += (_, _) => TryAct(() => _controller.HumanReact(Reaction.Pon));
        _pass.Click += (_, _) => TryAct(() => _controller.HumanReact(Reaction.Pass));
        _riichi.Click += (_, _) => ToggleRiichi();
        _kan.Click += (_, _) => OnKanClicked();
        _chi.Click += (_, _) => OnChiClicked();
        _next.Click += (_, _) => StartNextRound();
        _menu.Click += (_, _) => Close();
        _timer.Tick += (_, _) => OnTick();
        KeyDown += OnFormKeyDown;
        Shown += (_, _) => StartNextRound();
        FormClosed += (_, _) => _timer.Dispose();
    }

    private static Button ActionButton(string text, Color back) => new()
    {
        Text = text,
        Width = 96,
        Height = 38,
        Visible = false,
        FlatStyle = FlatStyle.Flat,
        BackColor = back,
        ForeColor = Color.White,
        Font = new Font("Segoe UI", 11, FontStyle.Bold),
        Margin = new Padding(4, 0, 4, 0),
    };

    private void StartNextRound()
    {
        _next.Visible = false;
        _log.Items.Clear();
        _sinceStepMs = 0;
        _actionSignature = string.Empty;
        _resultShown = false;
        _canvas.RiichiMode = false;
        _controller.StartNextRound();
        _timer.Start();
        Refresh2();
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
                ShowRoundResult(matchEnded: false);
                break;
            case ControllerState.MatchEnded:
                _timer.Stop();
                ShowRoundResult(matchEnded: true);
                break;
        }

        Refresh2();
    }

    /// <summary>Д5. Показує результат раунду (і підсумки партії) один раз; стіл за вікном уже з відкритими руками.</summary>
    private void ShowRoundResult(bool matchEnded)
    {
        if (_resultShown)
        {
            return;
        }

        _resultShown = true;
        Refresh2();
        _canvas.Update();

        if (_controller.Round is { Result: { } result } round)
        {
            using var dialog = new RoundResultForm(_controller.Match, round, result);
            dialog.ShowDialog(this);
        }

        if (matchEnded)
        {
            using var summary = new MatchResultForm(_controller.Match);
            summary.ShowDialog(this);
        }
    }

    // ---------- Дії людини ----------

    private void OnTileChosen(Tile tile)
    {
        var riichi = _canvas.RiichiMode;
        TryAct(() =>
        {
            if (riichi)
            {
                _controller.HumanRiichi(tile);
            }
            else
            {
                _controller.HumanDiscard(tile);
            }
        });
    }

    private void ToggleRiichi()
    {
        _canvas.RiichiMode = !_canvas.RiichiMode;
        _canvas.ClearSelection();
        _actionSignature = string.Empty;
        Refresh2();
    }

    private void OnKanClicked()
    {
        var round = _controller.Round;
        if (round is null)
        {
            return;
        }

        if (_controller.State == ControllerState.WaitingForHumanReaction)
        {
            TryAct(() => _controller.HumanReact(Reaction.Kan));
            return;
        }

        var choices = round.ClosedKanOptions()
            .Select(kind => ($"Закритий Кан {kind.DisplayName}", (Action)(() => _controller.HumanClosedKan(kind))))
            .Concat(round.AddedKanOptions()
                .Select(kind => ($"Кан з Пона {kind.DisplayName}", (Action)(() => _controller.HumanAddedKan(kind)))))
            .ToList();
        ChooseAction(_kan, choices);
    }

    private void OnChiClicked()
    {
        var round = _controller.Round;
        if (round is null)
        {
            return;
        }

        var choices = round.GetReactionOptions(_controller.HumanSeat).Chi
            .Select(option => ($"Ти: {option.A.DisplayName} + {option.B.DisplayName}",
                (Action)(() => _controller.HumanReact(Reaction.Chi(option.A, option.B)))))
            .ToList();
        ChooseAction(_chi, choices);
    }

    private void ChooseAction(Control anchor, List<(string Text, Action Action)> choices)
    {
        if (choices.Count == 1)
        {
            TryAct(choices[0].Action);
            return;
        }

        var menu = new ContextMenuStrip();
        foreach (var (text, action) in choices)
        {
            menu.Items.Add(text, null, (_, _) => TryAct(action));
        }

        menu.Show(anchor, new Point(0, -menu.Height));
    }

    private void TryAct(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            _status.Text = "Дію відхилено: " + ex.Message;
        }

        _canvas.RiichiMode = false;
        _canvas.ClearSelection();
        _actionSignature = string.Empty;
        Refresh2();
    }

    private void OnFormKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Space when _pass.Visible:
                _pass.PerformClick();
                e.Handled = true;
                break;
            case Keys.Enter when _tsumo.Visible:
                _tsumo.PerformClick();
                e.Handled = true;
                break;
            case Keys.Enter when _ron.Visible:
                _ron.PerformClick();
                e.Handled = true;
                break;
            case Keys.Escape:
                _canvas.RiichiMode = false;
                _canvas.ClearSelection();
                _actionSignature = string.Empty;
                Refresh2();
                e.Handled = true;
                break;
        }
    }

    // ---------- Відображення ----------

    private void Refresh2()
    {
        UpdateActions();
        UpdateStatus();
        _canvas.Invalidate();
    }

    private void UpdateActions()
    {
        var round = _controller.Round;
        if (round is null)
        {
            return;
        }

        var state = _controller.State;
        var me = round.Players[_controller.HumanSeat];
        var signature = $"{state}|{round.CurrentSeat}|{round.Phase}|{me.Hand.Count}|{me.LastDraw?.Id}|{me.Melds.Count}|" +
                        $"{round.LastDiscard?.Tile.Id}|{_canvas.RiichiMode}";
        if (signature == _actionSignature)
        {
            return;
        }

        _actionSignature = signature;
        var turn = state == ControllerState.WaitingForHumanTurn;
        var react = state == ControllerState.WaitingForHumanReaction;
        var options = react ? round.GetReactionOptions(_controller.HumanSeat) : ReactionOptions.None;

        _tsumo.Visible = turn && round.CanTsumo();
        _ron.Visible = react && options.CanRon;
        _riichi.Visible = turn && (_canvas.RiichiMode || (!me.IsRiichi && _canvas.RiichiOptions.Count > 0));
        _riichi.Text = _canvas.RiichiMode ? "Скасувати" : "Риити";
        _kan.Visible = (turn && (round.ClosedKanOptions().Count + round.AddedKanOptions().Count) > 0) || (react && options.CanKan);
        _pon.Visible = react && options.CanPon;
        _chi.Visible = react && options.Chi.Count > 0;
        _pass.Visible = react;
    }

    private void UpdateStatus()
    {
        var match = _controller.Match;
        _status.Text = _controller.State switch
        {
            ControllerState.WaitingForHumanTurn when _canvas.RiichiMode =>
                "Риити: оберіть кістку для скиду (підсвічені) — клік піднімає, другий клік скидає.",
            ControllerState.WaitingForHumanTurn =>
                "Ваш хід: клікніть кістку, щоб підняти, і ще раз — щоб скинути. Наведіть на кістку — побачите очікування після скиду.",
            ControllerState.WaitingForHumanReaction =>
                _controller.RonTimeLeft is { } left
                    ? $"Реакція на скид: Рон конфліктує з ботом, лишилось {left.TotalSeconds:0.0} с."
                    : "Реакція на скид: оберіть дію або Пас (Пробіл).",
            ControllerState.RoundEnded => "Раунд завершено.",
            ControllerState.MatchEnded => $"Партію завершено: {match.EndReason}.",
            _ => "Ходять боти…",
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
}
