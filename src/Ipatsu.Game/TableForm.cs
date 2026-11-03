using Ipatsu.Core;
using Ipatsu.Core.Audio;

namespace Ipatsu.Game;

/// <summary>
/// Д4. Вікно столу: полотно з кістками, кнопки дій (Цумо, Рон, Риити, Кан, Пон, Ти, Пас).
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
    private readonly Label _status = new() { Dock = DockStyle.Bottom, Height = 24, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };

    private readonly Button _tsumo = ActionButton(Loc.T("Цумо"), Color.FromArgb(190, 40, 40));
    private readonly Button _ron = ActionButton(Loc.T("Рон"), Color.FromArgb(190, 40, 40));
    private readonly Button _riichi = ActionButton(Loc.T("Риити"), Color.FromArgb(200, 110, 20));
    private readonly Button _kan = ActionButton(Loc.T("Кан"), Color.FromArgb(60, 90, 160));
    private readonly Button _pon = ActionButton(Loc.T("Пон"), Color.FromArgb(60, 90, 160));
    private readonly Button _chi = ActionButton(Loc.T("Ти"), Color.FromArgb(60, 90, 160));
    private readonly Button _pass = ActionButton(Loc.T("Пас"), Color.FromArgb(90, 90, 90));
    private readonly Button _next = new() { Text = Loc.T("Наступний раунд"), Width = 160, Height = 38, Visible = false };
    private readonly Button _menu = new() { Text = Loc.T("У меню"), Width = 100, Height = 38 };
    private readonly Button _rules = new() { Text = Loc.T("Правила (F1)"), Width = 110, Height = 38 };

    private readonly AudioEngine _audio;
    private readonly AudioObserver _audioObserver;

    private string _actionSignature = string.Empty;
    private int _sinceStepMs;
    private const int ResultDelayMs = 1100;

    private int _endedWaitMs;
    private bool _resultShown;

    /// <summary>Після перемоги коротко чекає, щоб на столі встигли відкритися руки й зіграв напис Рон/Цумо.</summary>
    private bool WaitForEndAnimation()
    {
        if (_resultShown || !_canvas.AnimationsEnabled || _endedWaitMs >= ResultDelayMs ||
            _controller.Round?.Result?.Outcome != RoundOutcome.Win)
        {
            return false;
        }

        _endedWaitMs += TickMs;
        return true;
    }

    public TableForm(UserSettings settings, bool thirteenOrphans = false)
    {
        _settings = settings;
        var match = new Match(settings.ToGameSettings());
        if (thirteenOrphans)
        {
            match.RigHumanStartingHand(Match.ThirteenOrphans());
        }

        _controller = new GameController(match, _ => BotFactory.Create(settings.BotLevel));
        _canvas = new TableCanvas(_controller) { Dock = DockStyle.Fill };
        _canvas.AnimationsEnabled = settings.Animations && settings.BotDelayMs > 0;
        _audio = new AudioEngine(settings.Volume);
        _audioObserver = new AudioObserver(_controller.HumanSeat);

        Text = Loc.T("Іпацу — стіл");
        ClientSize = new Size(1180, 880);
        MinimumSize = new Size(960, 720);
        StartPosition = FormStartPosition.CenterParent;
        KeyPreview = true;

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(6, 4, 0, 0), WrapContents = false };
        actions.Controls.AddRange(new Control[] { _tsumo, _ron, _riichi, _kan, _pon, _chi, _pass });

        var right = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 400, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 4, 6, 0) };
        right.Controls.Add(_menu);
        right.Controls.Add(_rules);
        right.Controls.Add(_next);

        var actionBar = new Panel { Dock = DockStyle.Bottom, Height = 48 };
        actionBar.Controls.Add(actions);
        actionBar.Controls.Add(right);

        Controls.Add(_canvas);
        Controls.Add(actionBar);
        Controls.Add(_status);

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
        _rules.Click += (_, _) => ShowRules();
        _timer.Tick += (_, _) => OnTick();
        KeyDown += OnFormKeyDown;
        Shown += (_, _) =>
        {
            _audio.StartMusic();
            StartNextRound();
        };
        FormClosed += (_, _) =>
        {
            _timer.Dispose();
            _audio.Dispose();
        };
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
        _sinceStepMs = 0;
        _actionSignature = string.Empty;
        _resultShown = false;
        _endedWaitMs = 0;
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
                if (WaitForEndAnimation())
                {
                    break;
                }

                _timer.Stop();
                _next.Visible = true;
                ShowRoundResult(matchEnded: false);
                break;
            case ControllerState.MatchEnded:
                if (WaitForEndAnimation())
                {
                    break;
                }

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
            .Select(kind => (Loc.T("Закритий Кан {0}", kind.DisplayName), (Action)(() => _controller.HumanClosedKan(kind))))
            .Concat(round.AddedKanOptions()
                .Select(kind => (Loc.T("Кан з Пона {0}", kind.DisplayName), (Action)(() => _controller.HumanAddedKan(kind)))))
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
            .Select(option => (Loc.T("Ти: {0} + {1}", option.A.DisplayName, option.B.DisplayName),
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
            _status.Text = Loc.T("Дію відхилено: {0}", ex.Message);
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
            case Keys.F1:
                ShowRules();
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

    /// <summary>Показує правила; поки вікно відкрите, гра на паузі (таймер зупинено), щоб боти не ходили і не спливав таймер Рон.</summary>
    private void ShowRules()
    {
        var wasRunning = _timer.Enabled;
        _timer.Stop();
        using (var form = new RulesForm())
        {
            form.ShowDialog(this);
        }

        if (wasRunning && !IsDisposed)
        {
            _timer.Start();
        }
    }

    // ---------- Відображення ----------

    private void Refresh2()
    {
        foreach (var sfx in _audioObserver.Observe(_controller.Round))
        {
            _audio.Play(sfx);
        }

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
        _riichi.Text = _canvas.RiichiMode ? Loc.T("Скасувати") : Loc.T("Риити");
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
                Loc.T("Риити: оберіть кістку (підсвічені) — перший клік показує, що потрібно для перемоги, другий клік скидає."),
            ControllerState.WaitingForHumanTurn =>
                Loc.T("Ваш хід: клікніть кістку, щоб підняти, і ще раз — щоб скинути."),
            ControllerState.WaitingForHumanReaction =>
                _controller.RonTimeLeft is { } left
                    ? Loc.T("Реакція на скид: Рон конфліктує з ботом, лишилось {0:0.0} с.", left.TotalSeconds)
                    : Loc.T("Реакція на скид: оберіть дію або Пас (Пробіл)."),
            ControllerState.RoundEnded => Loc.T("Раунд завершено."),
            ControllerState.MatchEnded => Loc.T("Партію завершено: {0}.", ResultFormatter.MatchEndReasonText(match.EndReason)),
            _ => Loc.T("Ходять боти…"),
        };
    }
}
