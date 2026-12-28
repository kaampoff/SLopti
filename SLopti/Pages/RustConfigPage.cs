namespace SLopti.Pages;

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка «Конфигуратор Rust»: подвкладки, 50 параметров с описаниями и raw-редактор client.cfg.</summary>
public class RustConfigPage : PageBase
{
    private readonly TextBlock _pathText;
    private readonly TextBlock _statusText;
    private readonly StackPanel _subHost = new();
    private readonly List<(ToggleButton chip, string groupId)> _subChips = new();
    private readonly Dictionary<string, FrameworkElement> _panels = new();
    private readonly Dictionary<string, Func<string>> _getters = new();
    private readonly Dictionary<string, Action<string>> _setters = new();
    private readonly Dictionary<string, string> _baseline = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _baselinePresent = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (CvarDef def, TextBlock nowText, TextBlock afterText)> _previewRows = new(StringComparer.OrdinalIgnoreCase);

    // Raw-редактор
    private readonly StackPanel _rawRows = new();
    private readonly TextBlock _rawCount;
    private TextBox _rawSearch;
    private readonly Dictionary<string, string> _rawValues = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _rawOriginal = new(StringComparer.OrdinalIgnoreCase);

    private string _rustPath;
    private bool _initialized;
    private string _currentGroup = "threads";

    public RustConfigPage(MainWindow host) : base(host)
    {
        AddHeader("Конфигуратор Rust",
            "Полный комбайн по client.cfg: 50 игровых параметров с понятными описаниями влияния на FPS и картинку, 3 пресета в один клик и редактор всего client.cfg.");

        // ---------- Папка Rust ----------
        _pathText = Ui.Mono("поиск...", 12.5, "Brush.Text");
        _pathText.TextWrapping = TextWrapping.Wrap;
        _statusText = Ui.Sub("Файлы игры не затрагиваются: изменяются только пользовательские конфиги в папке cfg. Перед каждой записью создаётся резервная копия.");
        _statusText.Margin = new Thickness(0, 6, 0, 0);

        var btns = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        void AddBtn(Button b) { b.Margin = new Thickness(0, 0, 8, 6); btns.Children.Add(b); }
        AddBtn(Ui.Btn("Найти заново", (_, _) => { _rustPath = null; DetectRust(); }, "Btn.Secondary", "refresh"));
        AddBtn(Ui.Btn("Открыть папку cfg", (_, _) => OpenCfgFolder(), "Btn.Secondary", "folder"));
        AddBtn(Ui.Btn("Откатить client.cfg", (_, _) => RollbackClient(), "Btn.Secondary", "refresh"));
        AddBtn(Ui.Btn("Откатить keys.cfg", (_, _) => RollbackKeys(), "Btn.Secondary", "refresh"));

        var pathBody = new StackPanel();
        var pathRow = new Grid();
        pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var lbl = Ui.Text("Папка Rust:", 12.5, "Brush.Muted");
        Grid.SetColumn(lbl, 0);
        pathRow.Children.Add(lbl);
        Grid.SetColumn(_pathText, 1);
        pathRow.Children.Add(_pathText);
        pathBody.Children.Add(pathRow);
        pathBody.Children.Add(_statusText);
        pathBody.Children.Add(btns);
        Add(Ui.Card(pathBody, 16), bottom: 14);

        // ---------- Подвкладки и контент ----------
        var configBody = new StackPanel();
        var chipWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        foreach (var (id, title) in RustCvarCatalog.Groups)
        {
            var chip = new ToggleButton { Style = Ui.SysStyle("Chip.Toggle"), Content = title, IsChecked = id == _currentGroup };
            string gid = id;
            chip.Click += (_, _) => ShowGroup(gid);
            _subChips.Add((chip, id));
            chipWrap.Children.Add(chip);
        }
        configBody.Children.Add(chipWrap);
        configBody.Children.Add(Ui.Divider());
        configBody.Children.Add(_subHost);
        Add(Ui.Card(configBody, 16));

        // ---------- Панели подвкладок ----------
        _panels["presets"] = BuildPresetsPanel();
        foreach (var (id, _) in RustCvarCatalog.Groups)
        {
            if (id == "presets" || id == "raw") continue;
            _panels[id] = BuildCvarsPanel(id);
        }
        _rawCount = Ui.Mono("", 11.5, "Brush.Dim");
        _rawCount.VerticalAlignment = VerticalAlignment.Center;
        _rawCount.Margin = new Thickness(0, 0, 0, 6);
        _panels["raw"] = BuildRawPanel();

        ShowGroup(_currentGroup);
    }

    // ==================== Навигация по подвкладкам ====================
    private void ShowGroup(string id)
    {
        if (!_panels.ContainsKey(id)) return;
        _currentGroup = id;
        foreach (var (chip, groupId) in _subChips) chip.IsChecked = groupId == id;
        _subHost.Children.Clear();
        _subHost.Children.Add(_panels[id]);
    }

    // ==================== Панель пресетов ====================
    private StackPanel BuildPresetsPanel()
    {
        var panel = new StackPanel();
        panel.Children.Add(Ui.Sub("Применение пресета перезаписывает только перечисленные параметры, остальные строки client.cfg остаются нетронутыми. Перед записью создаётся резервная копия."));

        var grid = new Grid { Margin = new Thickness(0, 12, 0, 0) };
        for (int i = 0; i < 3; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(BuildPresetCard(0, "balance", "Слабый CPU / Средний GPU", "Баланс",
            "graphics.quality \"2\" · gc.interval \"120\" · effects.maxgibs \"0\"\ngraphics.shadowdistance \"50\" · water.quality \"0\"\ntree.quality \"25\" · mesh.quality \"100\" · physics.steps \"60\"\ngc.buffer - автоматически по объёму ОЗУ"));
        grid.Children.Add(BuildPresetCard(1, "maxfps", "Максимальный FPS", "PvP",
            "graphics.quality \"0\" · shadowdistance \"0\"\nwater.quality \"0\" · tree.quality \"0\"\neffects.maxgibs \"0\" · mesh.quality \"100\"\ngc.buffer - автоматически, global.maxthreads = потоки CPU"));
        grid.Children.Add(BuildPresetCard(2, "clean", "Чистая картинка", "Без фризов",
            "graphics.quality \"2\" · shadowdistance \"150\"\nwater.quality \"1\" · tree.quality \"100\"\neffects.maxgibs \"0\" · mesh.quality \"100\"\ngc.buffer - автоматически по объёму ОЗУ"));
        panel.Children.Add(grid);
        return panel;
    }

    private Border BuildPresetCard(int column, string presetId, string title, string tag, string settingsList)
    {
        var sp = new StackPanel();
        var head = new StackPanel { Orientation = Orientation.Horizontal };
        head.Children.Add(Ui.H2(title));
        var badge = Ui.Badge(tag, "Brush.Accent", "Brush.AccentSoft");
        badge.Margin = new Thickness(8, 0, 0, 0);
        head.Children.Add(badge);
        sp.Children.Add(head);
        var list = Ui.Mono(settingsList, 11.5, "Brush.Muted");
        list.Margin = new Thickness(0, 10, 0, 12);
        list.TextWrapping = TextWrapping.Wrap;
        sp.Children.Add(list);
        string label = presetId == "balance" ? "Слабый CPU / Средний GPU (Баланс)"
                     : presetId == "maxfps" ? "Максимальный FPS (PvP)" : "Чистая картинка без фризов";
        var btn = Ui.Btn("Применить", (_, _) => ApplyPreset(presetId, label), "Btn.Primary", "check");
        btn.HorizontalAlignment = HorizontalAlignment.Left;
        sp.Children.Add(btn);
        var card = Ui.Card(sp, 14);
        card.Margin = new Thickness(column == 0 ? 0 : 5, 0, column == 2 ? 0 : 5, 0);
        Grid.SetColumn(card, column);
        return card;
    }

    // ==================== Панель параметров ====================
    private StackPanel BuildCvarsPanel(string group)
    {
        var defs = RustCvarCatalog.All.Where(d => d.Group == group).ToList();
        var panel = new StackPanel();

        string hint = group switch
        {
            "threads" => "Потоки, сборка мусора, физика и камера. Эти параметры сильнее всего влияют на плавность и отзывчивость.",
            "graphics" => "Качество графики, детализация и LOD. Уменьшайте по одному параметру и смотрите на FPS.",
            "effects" => "Тени, вода и постобработка. Здесь обычно скрыта основная часть нагрузки на видеокарту.",
            _ => "Звук, сеть и клиентские настройки камеры."
        };
        var intro = Ui.Sub($"{hint} Параметров в разделе: {defs.Count}. Под каждым контролом видно, что сейчас в client.cfg и что будет после сохранения.");
        intro.Margin = new Thickness(0, 0, 0, 8);
        intro.TextWrapping = TextWrapping.Wrap;
        panel.Children.Add(intro);

        foreach (var def in defs)
        {
            var row = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(330) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var left = new StackPanel();
            left.Children.Add(Ui.Mono(def.Key, 12.5, "Brush.Text"));
            var title = Ui.Text(def.Title, 11.5, "Brush.Muted", wrap: true);
            title.Margin = new Thickness(0, 2, 0, 0);
            left.Children.Add(title);
            Grid.SetColumn(left, 0);
            row.Children.Add(left);

            // Контрол + превью «Сейчас в client.cfg -> После сохранения»
            var editorPanel = new StackPanel { Margin = new Thickness(0, 0, 10, 0) };
            var editor = BuildEditor(def);
            editor.HorizontalAlignment = HorizontalAlignment.Left;
            editor.VerticalAlignment = VerticalAlignment.Center;
            editorPanel.Children.Add(editor);

            var nowLine = Ui.Mono("Сейчас в client.cfg: …", 10.5, "Brush.Muted");
            nowLine.TextWrapping = TextWrapping.Wrap;
            nowLine.Margin = new Thickness(0, 4, 0, 0);
            editorPanel.Children.Add(nowLine);
            var afterLine = Ui.Mono("После сохранения: …", 10.5, "Brush.Accent");
            afterLine.TextWrapping = TextWrapping.Wrap;
            afterLine.Margin = new Thickness(0, 1, 0, 0);
            editorPanel.Children.Add(afterLine);

            Grid.SetColumn(editorPanel, 1);
            row.Children.Add(editorPanel);
            _previewRows[def.Key] = (def, nowLine, afterLine);

            var desc = Ui.Text(def.Description, 12, "Brush.Muted", wrap: true);
            desc.Margin = new Thickness(0, 0, 0, 0);
            desc.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(desc, 2);
            row.Children.Add(desc);

            panel.Children.Add(row);
        }

        var bar = new WrapPanel { Margin = new Thickness(0, 12, 0, 0) };
        var save = Ui.Btn("Сохранить изменения в client.cfg", (_, _) => SaveCatalog(), "Btn.Primary", "check");
        save.Margin = new Thickness(0, 0, 8, 6);
        bar.Children.Add(save);
        var reload = Ui.Btn("Перечитать из файла", (_, _) => LoadValues(), "Btn.Secondary", "refresh");
        reload.Margin = new Thickness(0, 0, 8, 6);
        bar.Children.Add(reload);
        panel.Children.Add(bar);
        return panel;
    }

    private FrameworkElement BuildEditor(CvarDef def)
    {
        switch (def.Kind)
        {
            case CvarKind.IntRange:
            case CvarKind.FloatRange:
                {
                    bool isFloat = def.Kind == CvarKind.FloatRange;
                    var valText = Ui.Mono("0", 12, "Brush.Text");
                    valText.Width = 46;
                    valText.TextAlignment = TextAlignment.Right;
                    var slider = new Slider
                    {
                        Style = Ui.SysStyle("Slider.Dark"),
                        Minimum = def.Min,
                        Maximum = def.Max,
                        SmallChange = def.Step,
                        LargeChange = def.Step,
                        TickFrequency = def.Step,
                        IsSnapToTickEnabled = def.Step > 0,
                        Width = 150,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    string Fmt(double v) => isFloat ? v.ToString("0.##", CultureInfo.InvariantCulture) : ((int)Math.Round(v)).ToString(CultureInfo.InvariantCulture);
                    slider.ValueChanged += (_, _) => { valText.Text = Fmt(slider.Value); UpdatePreview(def.Key); };
                    var sp = new StackPanel { Orientation = Orientation.Horizontal };
                    sp.Children.Add(slider);
                    valText.Margin = new Thickness(8, 0, 0, 0);
                    valText.VerticalAlignment = VerticalAlignment.Center;
                    sp.Children.Add(valText);

                    _getters[def.Key] = () => Fmt(slider.Value);
                    _setters[def.Key] = v =>
                    {
                        double d;
                        if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                            double.TryParse(v, NumberStyles.Float, CultureInfo.CurrentCulture, out d);
                        if (double.IsNaN(d)) d = ParseDefault(def);
                        slider.Value = Math.Clamp(d, def.Min, def.Max);
                        valText.Text = Fmt(slider.Value);
                    };
                    return sp;
                }
            case CvarKind.Bool:
                {
                    var sw = new ToggleSwitch { VerticalAlignment = VerticalAlignment.Center };
                    sw.CheckedChanged += (_, _) => UpdatePreview(def.Key);
                    _getters[def.Key] = () => sw.IsChecked ? "True" : "False";
                    _setters[def.Key] = v => sw.IsChecked = ParseBool(v);
                    return sw;
                }
            case CvarKind.Choice:
                {
                    var values = new List<string>(def.Options);
                    var labels = new List<string>(def.OptionLabels.Length == def.Options.Length ? def.OptionLabels : def.Options);
                    var cb = new ComboBox { Style = Ui.SysStyle("Input.Combo"), Width = 246 };
                    foreach (var l in labels) cb.Items.Add(l);
                    cb.SelectedIndex = 0;
                    cb.SelectionChanged += (_, _) => UpdatePreview(def.Key);
                    _getters[def.Key] = () => cb.SelectedIndex >= 0 && cb.SelectedIndex < values.Count ? values[cb.SelectedIndex] : def.Default;
                    _setters[def.Key] = v =>
                    {
                        int idx = values.FindIndex(x => string.Equals(x, v, StringComparison.OrdinalIgnoreCase));
                        if (idx < 0)
                        {
                            values.Add(v);
                            string label = v + " (из файла)";
                            labels.Add(label);
                            cb.Items.Add(label);
                            idx = values.Count - 1;
                        }
                        cb.SelectedIndex = idx;
                    };
                    return cb;
                }
            default:
                {
                    var tb = Ui.Input("", def.Title, 130, mono: true);
                    tb.TextChanged += (_, _) => UpdatePreview(def.Key);
                    _getters[def.Key] = () => tb.Text.Trim();
                    _setters[def.Key] = v => tb.Text = v;
                    return tb;
                }
        }
    }

    private static bool ParseBool(string v)
    {
        if (string.IsNullOrWhiteSpace(v)) return false;
        v = v.Trim();
        return v.Equals("true", StringComparison.OrdinalIgnoreCase) || v == "1" || v.Equals("on", StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatCvarValue(CvarDef def, string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "не задано";
        value = value.Trim();
        if (def.Kind == CvarKind.Choice)
        {
            int idx = Array.FindIndex(def.Options, o => string.Equals(o, value, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0 && def.OptionLabels.Length == def.Options.Length) return def.OptionLabels[idx];
            return value;
        }
        if (def.Kind == CvarKind.Bool) return ParseBool(value) ? "True (включено)" : "False (выключено)";
        return value;
    }

    private void UpdatePreview(string key)
    {
        if (!_previewRows.TryGetValue(key, out var entry)) return;
        if (!_getters.TryGetValue(key, out var get)) return;
        var def = entry.def;
        string current = (get() ?? "").Trim();
        string baseline = _baseline.TryGetValue(key, out var b) ? b : def.Default;
        bool present = _baselinePresent.TryGetValue(key, out var p) && p;

        string nowValue = present
            ? FormatCvarValue(def, baseline)
            : $"не задан (по умолчанию {FormatCvarValue(def, baseline)})";
        entry.nowText.Text = "Сейчас в client.cfg: " + nowValue;

        bool changed = !string.Equals(current, baseline, StringComparison.OrdinalIgnoreCase);
        string afterValue = FormatCvarValue(def, current);
        entry.afterText.Text = changed
            ? "После сохранения: " + afterValue
            : "После сохранения: без изменений (" + afterValue + ")";
        entry.afterText.SetResourceReference(TextBlock.ForegroundProperty, changed ? "Brush.Accent" : "Brush.Muted");
    }

    private static double ParseDefault(CvarDef def)
    {
        double d;
        double.TryParse(def.Default, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
        return d;
    }

    // ==================== Raw-редактор ====================
    private StackPanel BuildRawPanel()
    {
        var panel = new StackPanel();
        panel.Children.Add(Ui.Sub("Таблица всех переменных из вашего client.cfg. Найдите ключ через поиск и отредактируйте значение прямо здесь. Сохраняются только изменённые вами строки, остальные остаются как были."));

        var bar = new WrapPanel { Margin = new Thickness(0, 8, 0, 8) };
        _rawSearch = Ui.Input("", "Поиск по названию ключа...", 260);
        _rawSearch.Margin = new Thickness(0, 0, 8, 6);
        _rawSearch.TextChanged += (_, _) => RebuildRawRows();
        bar.Children.Add(_rawSearch);
        var reload = Ui.Btn("Перечитать из файла", (_, _) => ReloadRaw(), "Btn.Secondary", "refresh");
        reload.Margin = new Thickness(0, 0, 8, 6);
        bar.Children.Add(reload);
        var save = Ui.Btn("Сохранить изменения raw", (_, _) => SaveRaw(), "Btn.Primary", "check");
        save.Margin = new Thickness(0, 0, 8, 6);
        bar.Children.Add(save);
        bar.Children.Add(_rawCount);
        panel.Children.Add(bar);

        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var h1 = Ui.Text("КЛЮЧ", 10.5, "Brush.Dim", FontWeights.SemiBold);
        Grid.SetColumn(h1, 0);
        header.Children.Add(h1);
        var h2 = Ui.Text("ЗНАЧЕНИЕ", 10.5, "Brush.Dim", FontWeights.SemiBold);
        Grid.SetColumn(h2, 1);
        header.Children.Add(h2);
        var h3 = Ui.Text("ОПИСАНИЕ", 10.5, "Brush.Dim", FontWeights.SemiBold);
        Grid.SetColumn(h3, 2);
        header.Children.Add(h3);
        panel.Children.Add(header);
        panel.Children.Add(Ui.Divider());
        panel.Children.Add(_rawRows);
        return panel;
    }

    private void ReloadRaw()
    {
        _rawValues.Clear();
        _rawOriginal.Clear();
        if (!string.IsNullOrEmpty(_rustPath))
        {
            var vals = RustConfigIO.ReadClientCfg(_rustPath);
            foreach (var kv in vals)
            {
                _rawValues[kv.Key] = kv.Value;
                _rawOriginal[kv.Key] = kv.Value;
            }
        }
        RebuildRawRows();
    }

    private void RebuildRawRows()
    {
        _rawRows.Children.Clear();
        string q = _rawSearch?.Text?.Trim() ?? "";
        var keys = _rawValues.Keys
            .Where(k => q.Length == 0 || k.Contains(q, StringComparison.OrdinalIgnoreCase))
            .OrderBy(k => k, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _rawCount.Text = $"Показано: {keys.Count} из {_rawValues.Count}";

        if (_rawValues.Count == 0)
        {
            _rawRows.Children.Add(Ui.Sub("client.cfg не найден или пока пуст - параметры появятся здесь после первого запуска игры или сохранения из конфигуратора."));
            return;
        }
        if (keys.Count == 0)
        {
            _rawRows.Children.Add(Ui.Sub("Ключи не найдены. Измените строку поиска."));
            return;
        }

        foreach (var key in keys)
        {
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(250) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var keyText = Ui.Mono(key, 12, "Brush.Text");
            keyText.TextWrapping = TextWrapping.Wrap;
            keyText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(keyText, 0);
            row.Children.Add(keyText);

            string k = key;
            var tb = Ui.Input(_rawValues[k], k, 236, mono: true);
            tb.Margin = new Thickness(0, 0, 8, 0);
            tb.TextChanged += (_, _) => _rawValues[k] = tb.Text;
            Grid.SetColumn(tb, 1);
            row.Children.Add(tb);

            var def = RustCvarCatalog.Find(k);
            string descText = def != null ? def.Title + ". " + def.Description : "Пользовательский параметр из вашего конфига.";
            var desc = Ui.Text(descText, 11.5, "Brush.Muted", wrap: true);
            desc.VerticalAlignment = VerticalAlignment.Center;
            desc.Margin = new Thickness(8, 0, 0, 0);
            Grid.SetColumn(desc, 2);
            row.Children.Add(desc);

            _rawRows.Children.Add(row);
        }
    }

    private void SaveRaw()
    {
        if (string.IsNullOrEmpty(_rustPath)) { DetectRust(); if (string.IsNullOrEmpty(_rustPath)) return; }
        if (_rawValues.Count == 0) { SetStatus("В client.cfg нет параметров для сохранения.", true); return; }
        var updates = new Dictionary<string, string>();
        foreach (var kv in _rawValues)
        {
            if (_rawOriginal.TryGetValue(kv.Key, out var orig) && orig == kv.Value) continue;
            if (string.IsNullOrWhiteSpace(kv.Value)) { SetStatus($"Параметр {kv.Key}: значение не может быть пустым.", true); return; }
            updates[kv.Key] = kv.Value.Trim();
        }
        if (updates.Count == 0) { SetStatus("Изменений в raw-редакторе нет.", false); return; }
        var (ok, msg) = RustConfigIO.WriteClientCfg(_rustPath, updates);
        SetStatus(ok ? $"Сохранено изменённых параметров: {updates.Count}. {msg}" : msg, !ok);
        if (ok) { LoadValues(); ReloadRaw(); }
    }

    // ==================== Загрузка и сохранение каталога ====================
    public override void OnActivated()
    {
        if (!_initialized)
        {
            _initialized = true;
            DetectRust();
        }
    }

    private void DetectRust()
    {
        _rustPath = SteamService.FindRustPath();
        if (string.IsNullOrEmpty(_rustPath))
        {
            _pathText.Text = "не найдена";
            SetStatus("Папка Rust не найдена через реестр Steam и libraryfolders.vdf. Проверьте установку игры.", true);
            return;
        }
        _pathText.Text = _rustPath;
        var cfg = RustConfigIO.ClientCfg(_rustPath);
        SetStatus(File.Exists(cfg)
            ? "client.cfg найден. Автобэкап выполняется перед каждой записью."
            : "client.cfg ещё не создан игрой - он будет создан при первом сохранении.", false);
        LoadValues();
        ReloadRaw();
    }

    private void LoadValues()
    {
        if (string.IsNullOrEmpty(_rustPath)) return;
        var vals = RustConfigIO.ReadClientCfg(_rustPath);
        var specs = QuickSpecs.Get();
        var defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["gc.buffer"] = LaunchOptionsService.BufferForRam(specs.ramGb).ToString(),
            ["global.maxthreads"] = Math.Min(specs.threads, 16).ToString()
        };
        foreach (var def in RustCvarCatalog.All)
        {
            if (!_setters.TryGetValue(def.Key, out var set)) continue;
            bool present = vals.TryGetValue(def.Key, out var cur) && !string.IsNullOrWhiteSpace(cur);
            string v = present ? cur : (defaults.TryGetValue(def.Key, out var d) ? d : def.Default);
            _baseline[def.Key] = v;
            _baselinePresent[def.Key] = present;
            set(v);
        }
        foreach (var key in _previewRows.Keys.ToList()) UpdatePreview(key);
    }

    private void SaveCatalog()
    {
        if (string.IsNullOrEmpty(_rustPath)) { DetectRust(); if (string.IsNullOrEmpty(_rustPath)) return; }
        var updates = new Dictionary<string, string>();
        var errors = new List<string>();
        foreach (var def in RustCvarCatalog.All)
        {
            if (!_getters.TryGetValue(def.Key, out var get)) continue;
            string v = get();
            switch (def.Kind)
            {
                case CvarKind.IntRange:
                    if (!int.TryParse(v, out int iv) || iv < (int)def.Min || iv > (int)def.Max)
                        errors.Add($"{def.Key}: целое число от {(int)def.Min} до {(int)def.Max}");
                    else updates[def.Key] = iv.ToString(CultureInfo.InvariantCulture);
                    break;
                case CvarKind.FloatRange:
                    if (!double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out double fv) || fv < def.Min || fv > def.Max)
                        errors.Add($"{def.Key}: число от {def.Min.ToString(CultureInfo.InvariantCulture)} до {def.Max.ToString(CultureInfo.InvariantCulture)}");
                    else updates[def.Key] = fv.ToString("0.##", CultureInfo.InvariantCulture);
                    break;
                case CvarKind.Text:
                    if (string.IsNullOrWhiteSpace(v)) errors.Add($"{def.Key}: значение не может быть пустым");
                    else updates[def.Key] = v.Trim();
                    break;
                default:
                    if (!string.IsNullOrWhiteSpace(v)) updates[def.Key] = v;
                    break;
            }
        }
        if (errors.Count > 0)
        {
            SetStatus("Проверьте значения: " + string.Join("; ", errors.Take(4)), true);
            return;
        }
        var (ok, msg) = RustConfigIO.WriteClientCfg(_rustPath, updates);
        SetStatus(ok ? $"{msg} Параметров записано: {updates.Count}." : msg, !ok);
        Host.SetStatus(msg);
        if (ok) { LoadValues(); ReloadRaw(); }
    }

    private void ApplyPreset(string presetId, string label)
    {
        if (string.IsNullOrEmpty(_rustPath)) { DetectRust(); if (string.IsNullOrEmpty(_rustPath)) return; }
        var specs = QuickSpecs.Get();
        var preset = RustConfigService.GetPreset(presetId, (int)Math.Round(specs.ramGb), specs.threads);
        var (ok, msg) = RustConfigIO.WriteClientCfg(_rustPath, preset);
        SetStatus(msg, !ok);
        Host.SetStatus(ok ? $"Пресет «{label}» применён к client.cfg." : msg);
        if (ok) { LoadValues(); ReloadRaw(); }
    }

    private void SetStatus(string text, bool error)
    {
        _statusText.Text = text;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Danger" : "Brush.Success");
    }

    private void OpenCfgFolder()
    {
        if (string.IsNullOrEmpty(_rustPath)) return;
        try
        {
            Directory.CreateDirectory(RustConfigIO.CfgDir(_rustPath));
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(RustConfigIO.CfgDir(_rustPath)) { UseShellExecute = true });
        }
        catch (Exception ex) { Host.SetStatus("Не удалось открыть папку: " + ex.Message); }
    }

    private void RollbackClient()
    {
        if (string.IsNullOrEmpty(_rustPath)) return;
        var ok = RustConfigIO.RestoreLatestClientCfg(_rustPath, out var msg);
        SetStatus(msg, !ok);
        Host.SetStatus(msg);
        if (ok) { LoadValues(); ReloadRaw(); }
    }

    private void RollbackKeys()
    {
        if (string.IsNullOrEmpty(_rustPath)) return;
        var ok = RustConfigIO.RestoreLatestKeysCfg(_rustPath, out var msg);
        SetStatus(msg, !ok);
        Host.SetStatus(msg);
    }
}
