namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка «Система и Сеть»: 34 твика с уровнями риска, описаниями, очиститель кэша ОЗУ (Standby List).</summary>
public class SystemTweaksPage : PageBase
{
    private readonly List<TweaksService.TweakInfo> _all;
    private readonly StackPanel _tweaksPanel = new();
    private readonly List<(TweaksService.TweakInfo tweak, Border badgeHolder, Button button, TextBlock nowText)> _rows = new();
    private readonly TextBlock _backupText;
    private readonly TextBlock _lastResult;
    private readonly StackPanel _adminBody = new();

    private readonly TextBlock _ramPercent;
    private readonly TextBlock _ramDetail;
    private readonly TextBlock _ramResult;
    private readonly Border _ramFill;
    private readonly Border _ramTrack;
    private readonly ToggleSwitch _ramAutoSwitch;
    private readonly DispatcherTimer _ramTimer;
    private readonly Button _ramCleanBtn;
    private bool _ramBusy;
    private DateTime _lastAutoClean = DateTime.MinValue;

    private TweakRisk? _filter;
    private readonly List<(ToggleButton chip, TweakRisk? risk)> _filterChips = new();

    public SystemTweaksPage(MainWindow host) : base(host)
    {
        _all = TweaksService.All();

        AddHeader("Система и Сеть",
            "34 твика Windows и сети с понятными описаниями и уровнями риска: Безопасно, Умеренно, Опасно. Перед каждым изменением ветки реестра автоматически экспортируются в .reg - откат одной кнопкой.");

        // ---------- Карточка прав администратора и отката ----------
        _backupText = Ui.Sub("Резервных копий реестра пока нет.");
        _backupText.Margin = new Thickness(0, 8, 0, 0);
        _lastResult = Ui.Sub("");
        _lastResult.Margin = new Thickness(0, 8, 0, 0);

        _adminBody.Children.Add(Ui.Sub("Твики, меняющие HKLM, службы и схемы питания, требуют прав администратора. Твики HKCU (мышь, интерфейс, уведомления) применяются без них."));
        if (!AdminHelper.IsAdmin)
        {
            var restart = Ui.Btn("Перезапустить от имени администратора", (_, _) =>
            {
                if (AdminHelper.RestartElevated()) Host.Close();
            }, "Btn.Secondary", "shield");
            restart.Margin = new Thickness(0, 10, 0, 0);
            restart.HorizontalAlignment = HorizontalAlignment.Left;
            _adminBody.Children.Add(restart);
        }
        else
        {
            var adminOk = Ui.Badge("ПРАВА АДМИНИСТРАТОРА: ЕСТЬ", "Brush.Success", "Brush.SuccessSoft");
            adminOk.Margin = new Thickness(0, 10, 0, 0);
            _adminBody.Children.Add(adminOk);
        }

        var rollback = Ui.Btn("Откатить последние изменения реестра", (_, _) => Rollback(), "Btn.Secondary", "refresh");
        rollback.Margin = new Thickness(0, 10, 0, 0);
        rollback.HorizontalAlignment = HorizontalAlignment.Left;
        _adminBody.Children.Add(rollback);
        _adminBody.Children.Add(_backupText);
        _adminBody.Children.Add(_lastResult);
        Add(Ui.Card(_adminBody, 16), bottom: 14);

        // ---------- Очиститель кэша ОЗУ (Standby List) ----------
        _ramPercent = Ui.Mono("0%", 26, "Brush.Text", FontWeights.SemiBold);
        _ramDetail = Ui.Sub("Чтение состояния памяти…");
        _ramDetail.Margin = new Thickness(0, 4, 0, 0);

        _ramTrack = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 10, 0, 0) };
        _ramTrack.SetResourceReference(Border.BackgroundProperty, "Brush.Border");
        _ramFill = new Border { Height = 6, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        _ramFill.SetResourceReference(Border.BackgroundProperty, "Brush.Accent");
        _ramTrack.Child = _ramFill;
        _ramTrack.SizeChanged += (_, _) => UpdateRamUi();

        _ramCleanBtn = Ui.Btn("Очистить кэш ОЗУ сейчас", (_, _) => CleanRamNow(), "Btn.Secondary", "cleanup");
        _ramAutoSwitch = new ToggleSwitch { IsChecked = Host.Settings.RamAutoClean, VerticalAlignment = VerticalAlignment.Center };
        _ramAutoSwitch.CheckedChanged += (_, _) =>
        {
            Host.Settings.RamAutoClean = _ramAutoSwitch.IsChecked;
            Host.SaveSettings();
            _ramResult.Text = _ramAutoSwitch.IsChecked
                ? "Автоочистка включена: при занятой ОЗУ более 80% Standby List будет очищаться автоматически (не чаще раза в 30 секунд)."
                : "Автоочистка выключена.";
            _ramResult.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Muted");
        };

        _ramResult = Ui.Sub("Очистка Standby List убирает из памяти кэш файлов, который Windows держит «на всякий случай». Это освобождает ОЗУ без перезагрузки и убирает фризы на 16 ГБ памяти.");
        _ramResult.Margin = new Thickness(0, 8, 0, 0);

        var ramBody = new StackPanel();
        var ramHead = new WrapPanel();
        var ramTitle = Ui.H2("Очиститель кэша ОЗУ (Standby List)");
        ramTitle.Margin = new Thickness(0, 0, 8, 0);
        ramHead.Children.Add(ramTitle);
        ramHead.Children.Add(Ui.Badge("БЕЗОПАСНО", "Brush.Success", "Brush.SuccessSoft"));
        ramBody.Children.Add(ramHead);

        var ramStatusRow = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        ramStatusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        ramStatusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Grid.SetColumn(_ramPercent, 0);
        ramStatusRow.Children.Add(_ramPercent);
        _ramDetail.VerticalAlignment = VerticalAlignment.Bottom;
        _ramDetail.Margin = new Thickness(12, 0, 0, 4);
        Grid.SetColumn(_ramDetail, 1);
        ramStatusRow.Children.Add(_ramDetail);
        ramBody.Children.Add(ramStatusRow);
        ramBody.Children.Add(_ramTrack);

        var ramAutoRow = new Grid { Margin = new Thickness(0, 10, 0, 0) };
        ramAutoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ramAutoRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var autoText = Ui.Text("Автоматически чистить Standby List в фоне, когда занято более 80% ОЗУ", 12.5, "Brush.Text");
        autoText.TextWrapping = TextWrapping.Wrap;
        Grid.SetColumn(autoText, 0);
        ramAutoRow.Children.Add(autoText);
        _ramAutoSwitch.Margin = new Thickness(10, 0, 0, 0);
        Grid.SetColumn(_ramAutoSwitch, 1);
        ramAutoRow.Children.Add(_ramAutoSwitch);
        ramBody.Children.Add(ramAutoRow);

        var ramBtns = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        _ramCleanBtn.Margin = new Thickness(0, 0, 8, 0);
        ramBtns.Children.Add(_ramCleanBtn);
        ramBody.Children.Add(ramBtns);
        ramBody.Children.Add(_ramResult);
        Add(Ui.Section("Оперативная память", null, ramBody), bottom: 14);

        _ramTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _ramTimer.Tick += (_, _) => RamTick();

        // ---------- Фильтр по уровню риска ----------
        var filterBody = new StackPanel();
        var chips = new WrapPanel();
        AddFilterChip(chips, "Все", null);
        AddFilterChip(chips, "Только безопасные", TweakRisk.Safe);
        AddFilterChip(chips, "Умеренные", TweakRisk.Moderate);
        AddFilterChip(chips, "Опасные", TweakRisk.Danger);
        filterBody.Children.Add(chips);

        var safeAll = Ui.Btn("Применить только безопасные твики (Рекомендуется)", (_, _) => ApplySafeAll(), "Btn.Primary", "shield");
        safeAll.Margin = new Thickness(0, 4, 0, 0);
        safeAll.HorizontalAlignment = HorizontalAlignment.Left;
        filterBody.Children.Add(safeAll);
        var safeNote = Ui.Sub("Кнопка применяет только твики с зелёным бейджем БЕЗОПАСНО. Умеренные и опасные твики включаются вручную и с подтверждением.");
        safeNote.Margin = new Thickness(0, 8, 0, 0);
        filterBody.Children.Add(safeNote);
        Add(Ui.Card(filterBody, 14), bottom: 14);

        // ---------- Список твиков ----------
        Add(_tweaksPanel);

        RefreshFilterChipStyles();
        RebuildTweakList();
    }

    private void AddFilterChip(WrapPanel parent, string title, TweakRisk? risk)
    {
        int count = risk == null ? _all.Count : _all.Count(t => t.Risk == risk.Value);
        var chip = new ToggleButton
        {
            Style = Ui.SysStyle("Chip.Toggle"),
            Content = $"{title} ({count})",
            IsChecked = risk == _filter
        };
        chip.Click += (_, _) =>
        {
            _filter = risk;
            RefreshFilterChipStyles();
            RebuildTweakList();
            Host.SetStatus("Фильтр твиков: " + title);
        };
        _filterChips.Add((chip, risk));
        parent.Children.Add(chip);
    }

    private void RefreshFilterChipStyles()
    {
        foreach (var (chip, risk) in _filterChips) chip.IsChecked = risk == _filter;
    }

    private static (string text, string colorKey, string softKey) RiskBadge(TweakRisk risk) => risk switch
    {
        TweakRisk.Safe => ("БЕЗОПАСНО", "Brush.Success", "Brush.SuccessSoft"),
        TweakRisk.Moderate => ("УМЕРЕННО", "Brush.Warn", "Brush.WarnSoft"),
        _ => ("ОПАСНО / ДЛЯ ПРОДВИНУТЫХ", "Brush.Danger", "Brush.DangerSoft")
    };

    private void RebuildTweakList()
    {
        _tweaksPanel.Children.Clear();
        _rows.Clear();

        foreach (var category in TweaksService.Categories)
        {
            var tweaks = _all.Where(t => t.Category == category && (_filter == null || t.Risk == _filter.Value)).ToList();
            if (tweaks.Count == 0) continue;

            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 8) };
            header.Children.Add(Ui.Text(category, 14, "Brush.Text", FontWeights.SemiBold));
            var cnt = Ui.Mono($"  {tweaks.Count}", 12, "Brush.Dim");
            header.Children.Add(cnt);
            _tweaksPanel.Children.Add(header);

            foreach (var t in tweaks) _tweaksPanel.Children.Add(BuildTweakCard(t));
            _tweaksPanel.Children.Add(new Border { Height = 4 });
        }

        if (_rows.Count == 0)
        {
            _tweaksPanel.Children.Add(Ui.Sub("В этой категории пока нет твиков."));
        }
        RefreshStates();
    }

    private Border BuildTweakCard(TweaksService.TweakInfo t)
    {
        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };

        var titleRow = new WrapPanel();
        var title = Ui.H2(t.Title);
        title.Margin = new Thickness(0, 0, 8, 2);
        titleRow.Children.Add(title);
        var (text, colorKey, softKey) = RiskBadge(t.Risk);
        var badge = Ui.Badge(text, colorKey, softKey);
        badge.Margin = new Thickness(0, 0, 0, 2);
        titleRow.Children.Add(badge);
        if (t.RequiresAdmin)
        {
            var adminBadge = Ui.Badge("НУЖНЫ ПРАВА АДМИНИСТРАТОРА", "Brush.Muted", "Brush.Hover");
            adminBadge.Margin = new Thickness(0, 0, 0, 2);
            titleRow.Children.Add(adminBadge);
        }
        left.Children.Add(titleRow);

        var what = Ui.Text(t.WhatItDoes, 12.5, "Brush.Muted", wrap: true);
        what.Margin = new Thickness(0, 5, 0, 0);
        left.Children.Add(what);

        var attention = Ui.Text(t.Attention, 12.5, "Brush.Text", wrap: true);
        attention.Margin = new Thickness(0, 4, 0, 0);
        attention.Opacity = 0.78;
        left.Children.Add(attention);

        // Превью «Сейчас -> После применения» (как в RustTweaker: пример до и после смены твика)
        var preview = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        var nowText = Ui.Mono("Сейчас: вычисляется…", 11, "Brush.Muted");
        nowText.TextWrapping = TextWrapping.Wrap;
        preview.Children.Add(nowText);
        var afterText = Ui.Mono("После применения: " + (string.IsNullOrEmpty(t.AfterValue) ? "по описанию твика" : t.AfterValue), 11, "Brush.Accent");
        afterText.TextWrapping = TextWrapping.Wrap;
        afterText.Margin = new Thickness(0, 2, 0, 0);
        preview.Children.Add(afterText);
        left.Children.Add(preview);

        var badgeHolder = new Border { Margin = new Thickness(0, 8, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
        left.Children.Add(badgeHolder);

        Grid.SetColumn(left, 0);
        body.Children.Add(left);

        var btn = Ui.Btn("Применить", null, "Btn.Primary", "check");
        btn.VerticalAlignment = VerticalAlignment.Center;
        var tweak = t;
        btn.Click += (_, _) => ApplyTweak(tweak);
        Grid.SetColumn(btn, 1);
        body.Children.Add(btn);

        var card = Ui.Card(body, 14);
        card.Margin = new Thickness(0, 0, 0, 10);
        _rows.Add((t, badgeHolder, btn, nowText));
        return card;
    }

    public override void OnActivated()
    {
        RefreshStates();
        RefreshBackupText();
        UpdateRamUi();
        _ramTimer.Start();
    }

    public override void OnDeactivated()
    {
        _ramTimer.Stop();
    }

    // ==================== Очиститель ОЗУ ====================
    private void RamTick()
    {
        UpdateRamUi();
    }

    private void UpdateRamUi()
    {
        var s = MemoryCleaner.GetStatus();
        _ramPercent.Text = s.LoadPercent + "%";
        double totalGb = s.TotalBytes / 1024.0 / 1024.0 / 1024.0;
        double availGb = s.AvailBytes / 1024.0 / 1024.0 / 1024.0;
        _ramDetail.Text = $"Занято {totalGb - availGb:0.0} ГБ из {totalGb:0.0} ГБ · свободно {availGb:0.0} ГБ";

        double width = _ramTrack.ActualWidth;
        if (width > 0)
            _ramFill.Width = Math.Max(2, width * Math.Clamp(s.LoadPercent / 100.0, 0, 1));
        _ramFill.SetResourceReference(Border.BackgroundProperty,
            s.LoadPercent >= 85 ? "Brush.Danger" : s.LoadPercent >= 70 ? "Brush.Warn" : "Brush.Accent");

        if (_ramAutoSwitch.IsChecked && s.LoadPercent >= 80 && !_ramBusy && (DateTime.Now - _lastAutoClean).TotalSeconds >= 30)
        {
            _lastAutoClean = DateTime.Now;
            PerformRamClean(true);
        }
    }

    private void CleanRamNow()
    {
        PerformRamClean(false);
    }

    private void PerformRamClean(bool auto)
    {
        if (_ramBusy) return;
        _ramBusy = true;
        try
        {
            var (ok, msg) = MemoryCleaner.PurgeStandbyList();
            _ramResult.Text = (auto ? "Автоочистка: " : "") + msg;
            _ramResult.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Brush.Success" : "Brush.Warn");
            Host.SetStatus(msg);
            if (ok) UpdateRamUi();
        }
        finally { _ramBusy = false; }
    }

    // ==================== Твики ====================
    private void RefreshStates()
    {
        foreach (var (tweak, badgeHolder, button, nowText) in _rows)
        {
            bool applied = false;
            try { applied = tweak.IsApplied(); } catch { }
            badgeHolder.Child = applied
                ? Ui.Badge("ПРИМЕНЕНО", "Brush.Success", "Brush.SuccessSoft")
                : tweak.RequiresAdmin && !AdminHelper.IsAdmin
                    ? Ui.Badge("ТРЕБУЮТСЯ ПРАВА АДМИНИСТРАТОРА", "Brush.Warn", "Brush.WarnSoft")
                    : Ui.Badge("НЕ ПРИМЕНЕНО", "Brush.Muted", "Brush.Hover");
            button.Content = applied ? "Применить снова" : "Применить";
            button.Style = Ui.SysStyle(applied ? "Btn.Secondary" : "Btn.Primary");

            string cur = "";
            try { cur = tweak.CurrentValue?.Invoke() ?? ""; } catch { }
            if (string.IsNullOrEmpty(cur)) cur = "не определено";
            nowText.Text = "Сейчас: " + cur;
            nowText.SetResourceReference(TextBlock.ForegroundProperty, applied ? "Brush.Success" : "Brush.Muted");
        }
    }

    private void ApplyTweak(TweaksService.TweakInfo t)
    {
        if (t.Risk == TweakRisk.Danger)
        {
            if (!ConfirmDanger(t))
            {
                Host.SetStatus("Опасный твик отменён: " + t.Title);
                return;
            }
        }
        if (t.RequiresAdmin && !AdminHelper.IsAdmin)
        {
            SetResult($"Твик «{t.Title}» требует прав администратора. Перезапустите SLopti от имени администратора и повторите.", true);
            return;
        }
        string backupDir = TweaksService.BackupRegistryKeys(t);
        var (ok, msg) = t.Apply();
        SetResult(msg + (backupDir != null ? " Резервная копия реестра создана." : ""), !ok);
        RefreshStates();
        RefreshBackupText();
        Host.SetStatus(msg);
    }

    private void ApplySafeAll()
    {
        var safe = _all.Where(t => t.Risk == TweakRisk.Safe).ToList();
        if (safe.Count == 0) return;
        int applied = 0, skippedAdmin = 0, failed = 0;
        var messages = new List<string>();
        foreach (var t in safe)
        {
            if (t.RequiresAdmin && !AdminHelper.IsAdmin) { skippedAdmin++; continue; }
            if (t.Id == "dns") continue; // разовая очистка DNS в пакетный режим не входит
            TweaksService.BackupRegistryKeys(t);
            var (ok, msg) = t.Apply();
            if (ok) applied++; else { failed++; messages.Add(t.Title + ": " + msg); }
        }
        string summary = $"Безопасные твики: применено {applied} из {safe.Count - 1}.";
        if (skippedAdmin > 0) summary += $" Пропущено без прав администратора: {skippedAdmin}.";
        if (failed > 0) summary += $" Ошибок: {failed}. " + string.Join(" ", messages.Take(3));
        SetResult(summary, failed > 0 || skippedAdmin > 0);
        RefreshStates();
        RefreshBackupText();
        Host.SetStatus(summary);
    }

    private void RefreshBackupText()
    {
        var dir = TweaksService.GetLatestRegistryBackupDir();
        _backupText.Text = "Последняя резервная копия реестра: " + (dir ?? "нет");
    }

    private void SetResult(string text, bool error)
    {
        _lastResult.Text = text;
        _lastResult.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Danger" : "Brush.Success");
    }

    private void Rollback()
    {
        var (ok, msg) = TweaksService.RestoreLatestRegistryBackup();
        SetResult(msg, !ok);
        RefreshStates();
        Host.SetStatus(msg);
    }

    // ==================== Модальное предупреждение для опасных твиков ====================
    private bool ConfirmDanger(TweaksService.TweakInfo t)
    {
        bool result = false;
        var w = new Window
        {
            Width = 600,
            SizeToContent = SizeToContent.Height,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Host,
            ShowInTaskbar = false,
            Title = "Подтверждение опасного твика"
        };

        var root = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(22),
            Background = (Brush)Application.Current.FindResource("Brush.Surface"),
            BorderBrush = (Brush)Application.Current.FindResource("Brush.Danger")
        };
        root.MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) w.DragMove(); };
        w.Content = root;

        var sp = new StackPanel();

        var head = new WrapPanel();
        var badge = Ui.Badge("ОПАСНО / ДЛЯ ПРОДВИНУТЫХ", "Brush.Danger", "Brush.DangerSoft");
        badge.Margin = new Thickness(0, 0, 10, 4);
        head.Children.Add(badge);
        var title = Ui.Text(t.Title, 16, "Brush.Text", FontWeights.SemiBold);
        title.TextWrapping = TextWrapping.Wrap;
        title.Margin = new Thickness(0, 0, 0, 4);
        head.Children.Add(title);
        sp.Children.Add(head);

        var intro = Ui.Sub("Этот твик меняет глубокие настройки Windows. Прочитайте, что именно изменится, и чем это рискованно.");
        intro.Margin = new Thickness(0, 8, 0, 0);
        sp.Children.Add(intro);

        sp.Children.Add(LabelBlock("ЧТО ИЗМЕНИТСЯ В РЕЕСТРЕ WINDOWS И СИСТЕМЕ"));
        var changesBox = new Border
        {
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 10, 12, 10),
            Margin = new Thickness(0, 6, 0, 0),
            Background = (Brush)Application.Current.FindResource("Brush.Surface2"),
            BorderBrush = (Brush)Application.Current.FindResource("Brush.Border")
        };
        var changes = Ui.Mono(t.RegistryChanges, 11.5, "Brush.Text");
        changes.TextWrapping = TextWrapping.Wrap;
        changesBox.Child = changes;
        sp.Children.Add(changesBox);

        sp.Children.Add(LabelBlock("ЧЕМ ЭТО РИСКОВАННО"));
        var risk = Ui.Text(t.Attention, 12.5, "Brush.Text", wrap: true);
        risk.Margin = new Thickness(0, 6, 0, 0);
        sp.Children.Add(risk);

        var backupNote = Ui.Sub("Перед применением SLopti автоматически создаст резервную копию затронутых веток реестра в формате .reg. Откат доступен кнопкой «Откатить последние изменения реестра». Для твиков служб и сжатия памяти откат выполняется возвратом службы или командой Enable-MMAgent -mc.");
        backupNote.Margin = new Thickness(0, 12, 0, 0);
        sp.Children.Add(backupNote);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var cancel = Ui.Btn("Отмена", (_, _) => { result = false; w.Close(); }, "Btn.Secondary");
        cancel.Margin = new Thickness(0, 0, 8, 0);
        buttons.Children.Add(cancel);

        var confirm = Ui.Btn("Я понимаю риск, применить (создастся бэкап)", (_, _) => { result = true; w.Close(); }, "Btn.Base");
        confirm.MinWidth = 300;
        confirm.FontWeight = FontWeights.SemiBold;
        confirm.SetResourceReference(Control.BackgroundProperty, "Brush.Danger");
        confirm.SetResourceReference(Control.BorderBrushProperty, "Brush.Danger");
        confirm.SetResourceReference(Control.ForegroundProperty, "Brush.Text");
        buttons.Children.Add(confirm);
        sp.Children.Add(buttons);

        root.Child = sp;
        w.ShowDialog();
        return result;
    }

    private static TextBlock LabelBlock(string text)
    {
        var tb = Ui.Text(text, 10.5, "Brush.Dim", FontWeights.SemiBold);
        tb.Margin = new Thickness(0, 14, 0, 0);
        return tb;
    }
}
