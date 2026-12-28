namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 9: Очистка и Параметры запуска Steam.</summary>
public class CleanupSteamPage : PageBase
{
    private readonly (int cores, int threads, double ramGb) _specs;
    private readonly ToggleSwitch _highSwitch;
    private readonly ToggleSwitch _nologSwitch;
    private readonly ToggleSwitch _manualSwitch;
    private readonly TextBox _coresBox;
    private readonly TextBox _threadsBox;
    private readonly TextBox _launchBox;
    private readonly TextBlock _hwInfo;
    private readonly TextBlock _launchStatus;
    private readonly TextBlock _currentOptions;
    private readonly TextBlock _cleanResult;
    private readonly List<(CleanupService.CleanItem item, CheckBox check, TextBlock sizeText)> _cleanRows = new();
    private readonly StackPanel _cleanPanel;
    private bool _sizesLoaded;
    private bool _sizesLoading;

    public CleanupSteamPage(MainWindow host) : base(host)
    {
        _specs = QuickSpecs.Get();
        AddHeader("Очистка и Параметры запуска Steam", "Умный генератор параметров запуска Rust под ваше железо с безопасной записью в localconfig.vdf и очистка кэшей/временных файлов.");

        // ================= Параметры запуска =================
        var launchBody = new StackPanel();

        _hwInfo = Ui.Sub($"Определено: {_specs.cores} физических ядер / {_specs.threads} логических потоков · ОЗУ {_specs.ramGb:0.#} ГБ → рекомендуемый gc.buffer: {LaunchOptionsService.BufferForRam(_specs.ramGb)}.");
        _hwInfo.Margin = new Thickness(0, 0, 0, 10);
        launchBody.Children.Add(_hwInfo);

        var optWrap = new WrapPanel();
        _highSwitch = new ToggleSwitch { IsChecked = true, Margin = new Thickness(0, 0, 8, 6), VerticalAlignment = VerticalAlignment.Center };
        optWrap.Children.Add(MakeToggleBlock(_highSwitch, "Приоритет -high"));
        _nologSwitch = new ToggleSwitch { IsChecked = true, Margin = new Thickness(0, 0, 8, 6), VerticalAlignment = VerticalAlignment.Center };
        optWrap.Children.Add(MakeToggleBlock(_nologSwitch, "Отключить логи -nolog"));
        _manualSwitch = new ToggleSwitch { IsChecked = false, Margin = new Thickness(0, 0, 8, 6), VerticalAlignment = VerticalAlignment.Center };
        optWrap.Children.Add(MakeToggleBlock(_manualSwitch, "Ручная корректировка потоков"));
        launchBody.Children.Add(optWrap);

        var manualRow = new WrapPanel { Margin = new Thickness(0, 4, 0, 8) };
        _coresBox = Ui.Input(_specs.cores.ToString(), "Ядра (cpuCount)", 70, mono: true);
        _coresBox.IsEnabled = false;
        _threadsBox = Ui.Input(_specs.threads.ToString(), "Потоки (exThreads)", 70, mono: true);
        _threadsBox.IsEnabled = false;
        _coresBox.Margin = new Thickness(0, 0, 10, 6);
        _threadsBox.Margin = new Thickness(0, 0, 10, 6);
        manualRow.Children.Add(Field("cpuCount (физические ядра)", _coresBox));
        manualRow.Children.Add(Field("exThreads (логические потоки)", _threadsBox));
        launchBody.Children.Add(manualRow);

        _launchBox = Ui.Input("", "Строка параметров запуска", double.NaN, mono: true);
        _launchBox.IsReadOnly = true;
        _launchBox.Height = 36;
        _launchBox.Margin = new Thickness(0, 0, 0, 8);
        launchBody.Children.Add(_launchBox);

        var launchBtns = new WrapPanel();
        var copyBtn = Ui.Btn("Копировать", (_, _) => CopyLaunch(), "Btn.Secondary", "copy");
        var refreshBtn = Ui.Btn("Обновить из localconfig.vdf", (_, _) => RefreshCurrentOptions(), "Btn.Secondary", "refresh");
        var writeBtn = Ui.Btn("Записать в localconfig.vdf", (_, _) => WriteLaunch(), "Btn.Primary", "check");
        foreach (var b in new[] { copyBtn, refreshBtn, writeBtn }) { b.Margin = new Thickness(0, 0, 8, 6); launchBtns.Children.Add(b); }
        launchBody.Children.Add(launchBtns);

        _currentOptions = Ui.Mono("Сейчас в localconfig.vdf: …", 11.5, "Brush.Muted");
        _currentOptions.TextWrapping = TextWrapping.Wrap;
        _currentOptions.Margin = new Thickness(0, 2, 0, 0);
        launchBody.Children.Add(_currentOptions);

        _launchStatus = Ui.Sub("");
        _launchStatus.Margin = new Thickness(0, 6, 0, 0);
        launchBody.Children.Add(_launchStatus);

        var flagsTitle = Ui.Text("Пояснение флагов", 12.5, "Brush.Text", FontWeights.SemiBold);
        flagsTitle.Margin = new Thickness(0, 12, 0, 4);
        launchBody.Children.Add(flagsTitle);
        var flags = new[]
        {
            "-high - запуск процесса игры с высоким приоритетом CPU.",
            "-cpuCount=N - число физических ядер, выделяемых игре (обычно равно числу ядер CPU).",
            "-exThreads=N - число логических потоков (обычно равно числу потоков CPU).",
            "-gc.buffer N - буфер сборщика мусора: 1024 для ≤8 ГБ ОЗУ, 2048 для 16 ГБ, 4096 для ≥32 ГБ.",
            "-nolog - отключает запись логов (меньше обращений к диску).",
            "Устаревшие и вредные флаги (-force-feature-level-*, -no-singlethreaded, -maxmem) не используются."
        };
        foreach (var f in flags)
        {
            var line = Ui.Text("•  " + f, 12, "Brush.Muted", wrap: true);
            line.Margin = new Thickness(0, 2, 0, 0);
            launchBody.Children.Add(line);
        }
        Add(Ui.Section("Параметры запуска Steam под ваше железо", "Строка формируется автоматически: cpuCount, exThreads и gc.buffer подбираются по характеристикам ПК. Запись - только в localconfig.vdf с резервной копией, старые сломанные параметры заменяются.", launchBody), bottom: 14);

        // ================= Очистка =================
        var cleanBody = new StackPanel();
        _cleanPanel = new StackPanel();
        cleanBody.Children.Add(_cleanPanel);

        var cleanBtns = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        var refreshSizes = Ui.Btn("Обновить размеры", (_, _) => { _sizesLoaded = false; RefreshSizes(); }, "Btn.Secondary", "refresh");
        refreshSizes.Margin = new Thickness(0, 0, 8, 6);
        cleanBtns.Children.Add(refreshSizes);
        var cleanBtn = Ui.Btn("Очистить выбранное", (_, _) => CleanSelected(), "Btn.Primary", "trash");
        cleanBtn.Margin = new Thickness(0, 8, 0, 6);
        cleanBtns.Children.Add(cleanBtn);
        cleanBody.Children.Add(cleanBtns);

        _cleanResult = Ui.Sub("Отметьте категории и нажмите «Очистить выбранное» - SLopti покажет, сколько МБ освобождено.");
        cleanBody.Children.Add(_cleanResult);

        BuildCleanRows();
        Add(Ui.Section("Безопасная очистка", "Кэш шейдеров DirectX, кэш NVIDIA/AMD, %temp% и логи/краши Rust. Удаляются только файлы выбранных категорий; заблокированные файлы пропускаются.", cleanBody));

        // события после инициализации
        _highSwitch.CheckedChanged += (_, _) => RebuildLaunch();
        _nologSwitch.CheckedChanged += (_, _) => RebuildLaunch();
        _manualSwitch.CheckedChanged += (_, _) =>
        {
            _coresBox.IsEnabled = _manualSwitch.IsChecked;
            _threadsBox.IsEnabled = _manualSwitch.IsChecked;
            RebuildLaunch();
        };
        _coresBox.TextChanged += (_, _) => { if (_manualSwitch.IsChecked) RebuildLaunch(); };
        _threadsBox.TextChanged += (_, _) => { if (_manualSwitch.IsChecked) RebuildLaunch(); };

        RebuildLaunch();
        RefreshCurrentOptions();
    }

    private static StackPanel Field(string label, FrameworkElement input)
    {
        var sp = new StackPanel();
        var l = Ui.Text(label, 11.5, "Brush.Muted");
        l.Margin = new Thickness(0, 0, 0, 4);
        sp.Children.Add(l);
        sp.Children.Add(input);
        return sp;
    }

    private static StackPanel MakeToggleBlock(ToggleSwitch sw, string label)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 18, 6) };
        sw.Margin = new Thickness(0, 0, 8, 0);
        sw.VerticalAlignment = VerticalAlignment.Center;
        sp.Children.Add(sw);
        sp.Children.Add(Ui.Text(label, 12.5, "Brush.Text"));
        return sp;
    }

    // ---------- Параметры запуска ----------
    private void RebuildLaunch()
    {
        int cores = _specs.cores, threads = _specs.threads;
        if (_manualSwitch.IsChecked)
        {
            if (int.TryParse(_coresBox.Text.Trim(), out int c) && c >= 1 && c <= 64) cores = c;
            if (int.TryParse(_threadsBox.Text.Trim(), out int t) && t >= 1 && t <= 128) threads = Math.Max(cores, t);
            else threads = Math.Max(cores, _specs.threads);
        }
        _launchBox.Text = LaunchOptionsService.Build(cores, threads, _specs.ramGb, _highSwitch.IsChecked, _nologSwitch.IsChecked, cores, threads);
    }

    private void CopyLaunch()
    {
        try
        {
            Clipboard.SetText(_launchBox.Text);
            SetLaunchStatus("Строка параметров запуска скопирована в буфер обмена.", false);
        }
        catch
        {
            SetLaunchStatus("Не удалось скопировать в буфер обмена.", true);
        }
    }

    private void RefreshCurrentOptions()
    {
        var path = SteamService.FindLocalConfigPath();
        if (string.IsNullOrEmpty(path))
        {
            _currentOptions.Text = "localconfig.vdf не найден - запустите Steam хотя бы один раз.";
            return;
        }
        var cur = LaunchOptionsService.ReadLaunchOptions(path);
        _currentOptions.Text = string.IsNullOrWhiteSpace(cur)
            ? "Сейчас в localconfig.vdf: параметры запуска не заданы."
            : $"Сейчас в localconfig.vdf: «{cur}»";
    }

    private void WriteLaunch()
    {
        if (ProcessRunner.IsProcessRunning("steam"))
        {
            SetLaunchStatus("Steam запущен. Полностью закройте Steam (включая значок в трее) и повторите запись.", true);
            return;
        }
        var path = SteamService.FindLocalConfigPath();
        if (string.IsNullOrEmpty(path))
        {
            SetLaunchStatus("localconfig.vdf не найден - запустите Steam хотя бы один раз.", true);
            return;
        }
        string opts = _launchBox.Text?.Trim() ?? "";
        if (opts.Length == 0)
        {
            SetLaunchStatus("Строка параметров пустая.", true);
            return;
        }
        var (ok, msg) = LaunchOptionsService.WriteLaunchOptions(path, opts);
        SetLaunchStatus(msg, !ok);
        Host.SetStatus(msg);
        if (ok) RefreshCurrentOptions();
    }

    private void SetLaunchStatus(string text, bool error)
    {
        _launchStatus.Text = text;
        _launchStatus.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Danger" : "Brush.Success");
    }

    // ---------- Очистка ----------
    private void BuildCleanRows()
    {
        _cleanPanel.Children.Clear();
        _cleanRows.Clear();
        string rustPath = Host.Settings.RustPath;
        if (string.IsNullOrEmpty(rustPath)) rustPath = SteamService.FindRustPath();

        var items = CleanupService.GetItems(rustPath);
        bool first = true;
        foreach (var item in items)
        {
            if (!first) _cleanPanel.Children.Add(Ui.Divider());
            first = false;

            var row = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });

            var left = new StackPanel { Orientation = Orientation.Horizontal };
            var check = new CheckBox { Style = Ui.SysStyle("Check.Dark"), IsChecked = true, VerticalAlignment = VerticalAlignment.Center, Content = null };
            check.Margin = new Thickness(0, 0, 8, 0);
            left.Children.Add(check);
            var textStack = new StackPanel();
            textStack.Children.Add(Ui.Text(item.Title, 12.5, "Brush.Text"));
            var desc = Ui.Text(item.Description, 11.5, "Brush.Dim", wrap: true);
            desc.Margin = new Thickness(0, 2, 0, 0);
            textStack.Children.Add(desc);
            left.Children.Add(textStack);
            Grid.SetColumn(left, 0);
            row.Children.Add(left);

            var sizeText = Ui.Mono("…", 12, "Brush.Muted");
            sizeText.HorizontalAlignment = HorizontalAlignment.Right;
            sizeText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(sizeText, 1);
            row.Children.Add(sizeText);

            _cleanPanel.Children.Add(row);
            _cleanRows.Add((item, check, sizeText));
        }
    }

    private async void RefreshSizes()
    {
        if (_sizesLoading) return;
        _sizesLoading = true;
        foreach (var r in _cleanRows) r.sizeText.Text = "…";
        try
        {
            var items = _cleanRows.Select(r => r.item).ToList();
            var sizes = await Task.Run(() => items.Select(i => CleanupService.GetSizeMb(i)).ToList());
            for (int i = 0; i < _cleanRows.Count && i < sizes.Count; i++)
                _cleanRows[i].sizeText.Text = FormatMb(sizes[i]);
            _sizesLoaded = true;
        }
        catch (Exception ex)
        {
            _cleanResult.Text = "Не удалось подсчитать размеры: " + ex.Message;
        }
        finally { _sizesLoading = false; }
    }

    private static string FormatMb(double mb)
    {
        if (mb <= 0) return "0 МБ";
        if (mb < 10) return $"{mb:0.0} МБ";
        return $"{mb:0.#} МБ";
    }

    private async void CleanSelected()
    {
        var selected = _cleanRows.Where(r => r.check.IsChecked == true).Select(r => r.item).ToList();
        if (selected.Count == 0)
        {
            _cleanResult.Text = "Не выбрано ни одной категории.";
            _cleanResult.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Warn");
            return;
        }
        var confirm = MessageBox.Show(Host, "Очистить выбранные категории?\n\n" + string.Join("\n", selected.Select(s => "• " + s.Title)) + "\n\nФайлы будут удалены безвозвратно (заблокированные файлы пропускаются).",
            "SLopti - подтверждение очистки", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        _cleanResult.Text = "Очистка…";
        _cleanResult.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Muted");
        try
        {
            var freed = await Task.Run(() => selected.Sum(s => CleanupService.Clean(s)));
            _cleanResult.Text = $"Очистка завершена. Освобождено: {FormatMb(freed)}.";
            _cleanResult.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Success");
            Host.SetStatus($"Очистка завершена: освобождено {FormatMb(freed)}");
            _sizesLoaded = false;
            RefreshSizes();
        }
        catch (Exception ex)
        {
            _cleanResult.Text = "Ошибка очистки: " + ex.Message;
            _cleanResult.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
        }
    }

    public override void OnActivated()
    {
        if (!_sizesLoaded && !_sizesLoading) RefreshSizes();
        RefreshCurrentOptions();
    }
}
