namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 2: Конфигуратор Rust (client.cfg &amp; keys.cfg).</summary>
public class RustConfigPage : PageBase
{
    private readonly TextBlock _pathText;
    private readonly TextBlock _statusText;
    private readonly TextBlock _bindsCurrent;
    private readonly Dictionary<string, Func<string>> _getters = new();
    private readonly Dictionary<string, Action<string>> _setters = new();
    private string _rustPath;
    private bool _initialized;

    public RustConfigPage(MainWindow host) : base(host)
    {
        AddHeader("Конфигуратор Rust", "Безопасная настройка client.cfg и keys.cfg: автопоиск папки Rust, резервные копии и откат, личные бинды сохраняются.");

        // ---- Папка Rust ----
        _pathText = Ui.Mono("поиск…", 12.5, "Brush.Text");
        _pathText.TextWrapping = TextWrapping.Wrap;
        _statusText = Ui.Sub("Файлы игры не затрагиваются: изменяются только пользовательские конфиги в папке cfg.");
        _statusText.Margin = new Thickness(0, 6, 0, 0);

        var bFind = Ui.Btn("Найти заново", (_, _) => { _rustPath = null; DetectRust(); }, "Btn.Secondary", "refresh");
        var bOpen = Ui.Btn("Открыть папку cfg", (_, _) => OpenCfgFolder(), "Btn.Secondary", "folder");
        var bRollClient = Ui.Btn("Откатить client.cfg", (_, _) => RollbackClient(), "Btn.Secondary", "refresh");
        var bRollKeys = Ui.Btn("Откатить keys.cfg", (_, _) => RollbackKeys(), "Btn.Secondary", "refresh");
        var btns = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var b in new[] { bFind, bOpen, bRollClient, bRollKeys }) { b.Margin = new Thickness(0, 0, 8, 6); btns.Children.Add(b); }

        var pathBody = new StackPanel();
        var pathRow = new Grid();
        pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
        pathRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var lbl = Ui.Text("Папка Rust:", 12.5, "Brush.Muted");
        Grid.SetColumn(lbl, 0); pathRow.Children.Add(lbl);
        Grid.SetColumn(_pathText, 1); pathRow.Children.Add(_pathText);
        pathBody.Children.Add(pathRow);
        pathBody.Children.Add(_statusText);
        pathBody.Children.Add(btns);
        Add(Ui.Card(pathBody, 16), bottom: 14);

        // ---- Пресеты ----
        var presetsGrid = new Grid();
        for (int i = 0; i < 3; i++) presetsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        presetsGrid.Children.Add(BuildPresetCard(0, "balance", "Слабый CPU / Средний GPU", "Баланс",
            "graphics.quality \"2\" · gc.interval \"120\" · effects.maxgibs \"0\"\ngraphics.shadowdistance \"50\" · water.quality \"0\"\ntree.quality \"25\" · mesh.quality \"100\" · physics.steps \"60\"\ngc.buffer — автоматически по объёму ОЗУ"));
        presetsGrid.Children.Add(BuildPresetCard(1, "maxfps", "Максимальный FPS", "PvP",
            "graphics.quality \"0\" · shadowdistance \"0\"\nwater.quality \"0\" · tree.quality \"0\"\neffects.maxgibs \"0\" · mesh.quality \"100\"\ngc.buffer — автоматически, global.maxthreads = потоки CPU"));
        presetsGrid.Children.Add(BuildPresetCard(2, "clean", "Чистая картинка", "Без фризов",
            "graphics.quality \"2\" · shadowdistance \"150\"\nwater.quality \"1\" · tree.quality \"100\"\neffects.maxgibs \"0\" · mesh.quality \"100\"\ngc.buffer — автоматически по объёму ОЗУ"));
        Add(Ui.Section("Пресеты в один клик", "Применение перезаписывает только перечисленные параметры, остальные строки client.cfg остаются нетронутыми.", presetsGrid), bottom: 14);

        // ---- Тонкая настройка ----
        var cvars = new StackPanel();
        AddCvarCombo(cvars, "graphics.quality", "Общее качество графики (0 — самый низкий, 2 — сбалансированный).", new[] { "0", "1", "2", "3", "4", "5" });
        AddCvarCombo(cvars, "gc.buffer", "Буфер сборщика мусора: 1024 (≤8 ГБ), 2048 (16 ГБ), 4096 (≥32 ГБ).", new[] { "1024", "2048", "4096" });
        AddCvarText(cvars, "gc.interval", "Интервал сборки мусора в секундах (рекомендуется 120).");
        AddCvarText(cvars, "global.maxthreads", "Число потоков для игровых задач (не больше логических потоков CPU).");
        AddCvarText(cvars, "effects.maxgibs", "Максимум гибсов (кусков тел) — 0 отключает, снижает нагрузку в боях.");
        AddCvarText(cvars, "graphics.shadowdistance", "Дальность теней (0 — полностью выключить).");
        AddCvarCombo(cvars, "water.quality", "Качество воды: 0 — выключена, 1 — низкое, 2 — высокое.", new[] { "0", "1", "2" });
        AddCvarText(cvars, "tree.quality", "Детализация деревьев 0–100 (25 — компромисс для PvP).");
        AddCvarCombo(cvars, "mesh.quality", "Качество мешей 50–100 (100 — без упрощения моделей игроков).", new[] { "50", "75", "100" });
        AddCvarCombo(cvars, "physics.steps", "Шагов физики в секунду (60 — стандарт).", new[] { "30", "60", "120" });

        var applyCustom = Ui.Btn("Записать выбранные значения", (_, _) => ApplyCustom(), "Btn.Primary", "check");
        applyCustom.Margin = new Thickness(0, 10, 0, 0);
        applyCustom.HorizontalAlignment = HorizontalAlignment.Left;
        cvars.Children.Add(applyCustom);
        Add(Ui.Section("Тонкая настройка client.cfg", "Построчный парсер «ключ \"значение\"»: комментарии, порядок строк и ваши личные параметры сохраняются.", cvars), bottom: 14);

        // ---- PvP-бинды ----
        var bindsBody = new StackPanel();
        bindsBody.Children.Add(Ui.Sub("Безопасные бинды без макросов и автоматизации стрельбы. Существующие бинды на те же клавиши заменяются, остальные личные бинды сохраняются."));
        var bindList = Ui.Mono("bind \"f1\" \"inventory.toggle; inventory.togglecrafting\"\nbind \"f2\" \"chat.toggle\"\nbind \"f3\" \"inventory.togglecrafting\"", 12, "Brush.Muted");
        bindList.Margin = new Thickness(0, 8, 0, 8);
        bindsBody.Children.Add(bindList);
        var applyBinds = Ui.Btn("Применить PvP-бинды", (_, _) => ApplyBinds(), "Btn.Primary", "check");
        applyBinds.HorizontalAlignment = HorizontalAlignment.Left;
        bindsBody.Children.Add(applyBinds);
        bindsBody.Children.Add(Ui.Divider());
        bindsBody.Children.Add(Ui.Text("Текущие бинды в keys.cfg:", 12, "Brush.Muted"));
        _bindsCurrent = Ui.Mono("—", 12, "Brush.Text");
        _bindsCurrent.TextWrapping = TextWrapping.Wrap;
        _bindsCurrent.Margin = new Thickness(0, 6, 0, 0);
        bindsBody.Children.Add(_bindsCurrent);
        Add(Ui.Section("PvP-бинды (keys.cfg)", null, bindsBody));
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
        var btn = Ui.Btn("Применить", (_, _) => ApplyPreset(presetId,
            presetId == "balance" ? "Слабый CPU / Средний GPU (Баланс)" :
            presetId == "maxfps" ? "Максимальный FPS (PvP)" : "Чистая картинка без фризов"), "Btn.Primary", "check");
        btn.HorizontalAlignment = HorizontalAlignment.Left;
        sp.Children.Add(btn);
        var card = Ui.Card(sp, 14);
        card.Margin = new Thickness(column == 0 ? 0 : 5, 0, column == 2 ? 0 : 5, 0);
        Grid.SetColumn(card, column);
        return card;
    }

    private void AddCvarCombo(StackPanel parent, string key, string desc, string[] options)
    {
        var cb = Ui.Combo(options, 0, 140);
        _getters[key] = () => cb.SelectedItem?.ToString() ?? options[0];
        _setters[key] = v =>
        {
            if (!cb.Items.Contains(v)) cb.Items.Add(v);
            cb.SelectedItem = v;
        };
        AddCvarRow(parent, key, desc, cb);
    }

    private void AddCvarText(StackPanel parent, string key, string desc)
    {
        var tb = Ui.Input("", key, 140, mono: true);
        _getters[key] = () => tb.Text.Trim();
        _setters[key] = v => tb.Text = v;
        AddCvarRow(parent, key, desc, tb);
    }

    private void AddCvarRow(StackPanel parent, string key, string desc, FrameworkElement editor)
    {
        var g = new Grid { Margin = new Thickness(0, 4, 0, 4) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var name = Ui.Mono(key, 12.5, "Brush.Text");
        Grid.SetColumn(name, 0); g.Children.Add(name);
        editor.Width = 140;
        editor.HorizontalAlignment = HorizontalAlignment.Left;
        Grid.SetColumn(editor, 1); g.Children.Add(editor);
        var d = Ui.Text(desc, 12, "Brush.Muted", wrap: true);
        d.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(d, 2); g.Children.Add(d);
        parent.Children.Add(g);
    }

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
            _statusText.Text = "Папка Rust не найдена через реестр Steam и libraryfolders.vdf. Проверьте установку игры.";
            _statusText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Warn");
            return;
        }
        _pathText.Text = _rustPath;
        var cfg = RustConfigIO.ClientCfg(_rustPath);
        _statusText.Text = File.Exists(cfg)
            ? "client.cfg найден. Автобэкап выполняется перед каждой записью."
            : "client.cfg ещё не создан игрой — он будет создан при первом применении.";
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Success");
        LoadValues();
        RefreshBinds();
    }

    private void LoadValues()
    {
        var vals = RustConfigIO.ReadClientCfg(_rustPath);
        var specs = QuickSpecs.Get();
        int buffer = LaunchOptionsService.BufferForRam(specs.ramGb);
        var defaults = new Dictionary<string, string>
        {
            ["graphics.quality"] = "2",
            ["gc.buffer"] = buffer.ToString(),
            ["gc.interval"] = "120",
            ["global.maxthreads"] = Math.Min(specs.threads, 8).ToString(),
            ["effects.maxgibs"] = "0",
            ["graphics.shadowdistance"] = "150",
            ["water.quality"] = "1",
            ["tree.quality"] = "25",
            ["mesh.quality"] = "100",
            ["physics.steps"] = "60"
        };
        foreach (var kv in defaults)
        {
            if (_setters.TryGetValue(kv.Key, out var set))
                set(vals.TryGetValue(kv.Key, out var cur) && !string.IsNullOrWhiteSpace(cur) ? cur : kv.Value);
        }
    }

    private void RefreshBinds()
    {
        var binds = RustConfigIO.ReadKeysBinds(_rustPath);
        if (binds.Count == 0)
        {
            _bindsCurrent.Text = "Файл keys.cfg отсутствует или бинды не заданы.";
            return;
        }
        _bindsCurrent.Text = string.Join("\n", binds.Take(14)) + (binds.Count > 14 ? $"\n… ещё {binds.Count - 14}" : "");
    }

    private void ApplyPreset(string presetId, string label)
    {
        if (string.IsNullOrEmpty(_rustPath)) { DetectRust(); if (string.IsNullOrEmpty(_rustPath)) return; }
        var specs = QuickSpecs.Get();
        var preset = RustConfigService.GetPreset(presetId, (int)Math.Round(specs.ramGb), specs.threads);
        var (ok, msg) = RustConfigIO.WriteClientCfg(_rustPath, preset);
        _statusText.Text = msg;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Brush.Success" : "Brush.Danger");
        Host.SetStatus(ok ? $"Пресет «{label}» применён к client.cfg." : msg);
        if (ok) LoadValues();
    }

    private void ApplyCustom()
    {
        if (string.IsNullOrEmpty(_rustPath)) { DetectRust(); if (string.IsNullOrEmpty(_rustPath)) return; }
        var specs = QuickSpecs.Get();
        var updates = new Dictionary<string, string>();
        var errors = new List<string>();

        foreach (var key in _getters.Keys)
        {
            var v = _getters[key]();
            switch (key)
            {
                case "gc.interval":
                    if (!int.TryParse(v, out var gi) || gi < 30 || gi > 600) errors.Add("gc.interval: целое число 30–600");
                    else updates[key] = gi.ToString();
                    break;
                case "global.maxthreads":
                    if (!int.TryParse(v, out var mt) || mt < 1 || mt > Math.Max(16, specs.threads * 2)) errors.Add($"global.maxthreads: целое число 1–{Math.Max(16, specs.threads * 2)}");
                    else updates[key] = mt.ToString();
                    break;
                case "effects.maxgibs":
                    if (!int.TryParse(v, out var mg) || mg < 0 || mg > 2000) errors.Add("effects.maxgibs: целое число 0–2000");
                    else updates[key] = mg.ToString();
                    break;
                case "graphics.shadowdistance":
                    if (!int.TryParse(v, out var sd) || sd < 0 || sd > 1000) errors.Add("graphics.shadowdistance: целое число 0–1000");
                    else updates[key] = sd.ToString();
                    break;
                case "tree.quality":
                    if (!int.TryParse(v, out var tq) || tq < 0 || tq > 100) errors.Add("tree.quality: целое число 0–100");
                    else updates[key] = tq.ToString();
                    break;
                default:
                    if (!string.IsNullOrWhiteSpace(v)) updates[key] = v;
                    break;
            }
        }
        if (errors.Count > 0)
        {
            _statusText.Text = "Проверьте значения: " + string.Join("; ", errors);
            _statusText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return;
        }
        var (ok, msg) = RustConfigIO.WriteClientCfg(_rustPath, updates);
        _statusText.Text = msg;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Brush.Success" : "Brush.Danger");
        Host.SetStatus(msg);
    }

    private void ApplyBinds()
    {
        if (string.IsNullOrEmpty(_rustPath)) { DetectRust(); if (string.IsNullOrEmpty(_rustPath)) return; }
        var (ok, msg) = RustConfigIO.WriteKeysCfg(_rustPath, RustConfigService.GetPvpBinds());
        _statusText.Text = msg;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Brush.Success" : "Brush.Danger");
        Host.SetStatus(msg);
        if (ok) RefreshBinds();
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
        _statusText.Text = msg;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Brush.Success" : "Brush.Warn");
        Host.SetStatus(msg);
        if (ok) LoadValues();
    }

    private void RollbackKeys()
    {
        if (string.IsNullOrEmpty(_rustPath)) return;
        var ok = RustConfigIO.RestoreLatestKeysCfg(_rustPath, out var msg);
        _statusText.Text = msg;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, ok ? "Brush.Success" : "Brush.Warn");
        Host.SetStatus(msg);
        if (ok) RefreshBinds();
    }
}
