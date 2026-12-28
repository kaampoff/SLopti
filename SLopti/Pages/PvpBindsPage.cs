namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка «PvP-бинды и фишки (keys.cfg)»: конструктор легальных консольных биндов с захватом клавиш.</summary>
public class PvpBindsPage : PageBase
{
    private sealed class FeatureState
    {
        public BindFeature Def;
        public bool Enabled;
        public string[] Keys;
        public int Slot = 4;
    }

    private readonly List<FeatureState> _states = new();
    private readonly TextBlock _statusText;
    private readonly TextBlock _currentBinds;
    private readonly StackPanel _customList = new();
    private readonly Button _customKeyBtn;
    private readonly TextBox _customCmdBox;
    private string _customKey = "";
    private string _rustPath;
    private bool _initialized;

    public PvpBindsPage(MainWindow host) : base(host)
    {
        AddHeader("PvP-бинды и фишки (keys.cfg)",
            "Конструктор легальных консольных биндов Rust: нажмите на поле клавиши и нажмите нужную кнопку на клавиатуре или мыши. Старые бинды на другие клавиши сохраняются, перед записью создаётся резервная копия.");

        // ---------- Верхняя карточка ----------
        _statusText = Ui.Sub("keys.cfg обновляется только по выбранным клавишам. Макросы отдачи и автоматизация стрельбы не используются - только штатные консольные команды Rust.");
        _statusText.Margin = new Thickness(0, 0, 0, 8);

        var topBody = new StackPanel();
        topBody.Children.Add(_statusText);
        var bar = new WrapPanel();
        void AddBar(Button b) { b.Margin = new Thickness(0, 0, 8, 6); bar.Children.Add(b); }
        AddBar(Ui.Btn("Записать выбранные бинды в keys.cfg", (_, _) => ApplyBinds(), "Btn.Primary", "check"));
        AddBar(Ui.Btn("Перечитать keys.cfg", (_, _) => RefreshCurrentBinds(), "Btn.Secondary", "refresh"));
        AddBar(Ui.Btn("Откатить keys.cfg", (_, _) => RollbackKeys(), "Btn.Secondary", "refresh"));
        AddBar(Ui.Btn("Открыть папку cfg", (_, _) => OpenCfgFolder(), "Btn.Secondary", "folder"));
        topBody.Children.Add(bar);
        Add(Ui.Card(topBody, 16), bottom: 14);

        // ---------- Карточки биндов ----------
        foreach (var def in PvpBindsData.Features)
        {
            var fs = new FeatureState
            {
                Def = def,
                Enabled = def.EnabledByDefault,
                Keys = def.Parts.Select(p => p.DefaultKey).ToArray(),
                Slot = 4
            };
            _states.Add(fs);
            Add(BuildFeatureCard(fs), bottom: 12);
        }

        // ---------- Свой бинд ----------
        var customBody = new StackPanel();
        customBody.Children.Add(Ui.Sub("Свой бинд: назначьте клавишу, введите любую консольную команду Rust (например: slot6;+use) и нажмите «Добавить». Свои бинды сохраняются между запусками и записываются вместе с остальными."));

        var addRow = new WrapPanel { Margin = new Thickness(0, 10, 0, 4) };
        _customKeyBtn = Ui.Btn("Назначить клавишу", null, "Btn.Outline");
        _customKeyBtn.Width = 170;
        _customKeyBtn.Margin = new Thickness(0, 0, 8, 6);
        _customKeyBtn.Click += (_, _) =>
        {
            _customKeyBtn.Content = "Нажмите клавишу...";
            Host.BeginKeyCapture(key =>
            {
                _customKey = key;
                _customKeyBtn.Content = key;
                _customKeyBtn.Style = Ui.SysStyle("Btn.Secondary");
                Host.SetStatus("Клавиша своего бинда: " + key);
            }, () =>
            {
                _customKeyBtn.Content = string.IsNullOrEmpty(_customKey) ? "Назначить клавишу" : _customKey;
            });
        };
        addRow.Children.Add(_customKeyBtn);

        _customCmdBox = Ui.Input("", "Команда, например: slot6;+use", 320, mono: true);
        _customCmdBox.Margin = new Thickness(0, 0, 8, 6);
        addRow.Children.Add(_customCmdBox);

        var addBtn = Ui.Btn("Добавить", (_, _) => AddCustomBind(), "Btn.Primary", "plus");
        addBtn.Margin = new Thickness(0, 0, 8, 6);
        addRow.Children.Add(addBtn);
        customBody.Children.Add(addRow);
        customBody.Children.Add(_customList);
        Add(Ui.Section("Свой бинд", null, customBody), bottom: 14);

        // ---------- Текущие бинды ----------
        _currentBinds = Ui.Mono("не прочитано", 12, "Brush.Text");
        _currentBinds.TextWrapping = TextWrapping.Wrap;
        Add(Ui.Section("Текущие бинды в keys.cfg", "Первые 14 строк файла. Полный список всегда можно открыть в папке cfg.", _currentBinds));

        RebuildCustomList();
    }

    private Border BuildFeatureCard(FeatureState fs)
    {
        var body = new StackPanel();

        var head = new Grid();
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = Ui.H2(fs.Def.Title);
        Grid.SetColumn(title, 0);
        head.Children.Add(title);
        var sw = new ToggleSwitch { IsChecked = fs.Enabled, VerticalAlignment = VerticalAlignment.Center, ToolTip = "Включить бинд в запись keys.cfg" };
        sw.CheckedChanged += (_, _) => fs.Enabled = sw.IsChecked;
        Grid.SetColumn(sw, 1);
        head.Children.Add(sw);
        body.Children.Add(head);

        var desc = Ui.Text(fs.Def.Description, 12.5, "Brush.Muted", wrap: true);
        desc.Margin = new Thickness(0, 6, 0, 2);
        body.Children.Add(desc);

        var note = Ui.Text(fs.Def.Note, 12, "Brush.Text", wrap: true);
        note.Opacity = 0.78;
        body.Children.Add(note);

        for (int i = 0; i < fs.Def.Parts.Count; i++)
        {
            int idx = i;
            var part = fs.Def.Parts[i];
            var row = new Grid { Margin = new Thickness(0, 8, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var lbl = Ui.Text(part.Label, 12, "Brush.Muted", wrap: true);
            lbl.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(lbl, 0);
            row.Children.Add(lbl);

            var keyBtn = Ui.Btn("", null, "Btn.Secondary");
            keyBtn.Width = 172;
            keyBtn.HorizontalAlignment = HorizontalAlignment.Left;
            keyBtn.FontFamily = (FontFamily)Application.Current.FindResource("Font.Mono");
            keyBtn.FontSize = 12;
            UpdateKeyButton(fs, idx, keyBtn);
            keyBtn.Click += (_, _) =>
            {
                keyBtn.Content = "Нажмите клавишу...";
                Host.BeginKeyCapture(key =>
                {
                    fs.Keys[idx] = key;
                    UpdateKeyButton(fs, idx, keyBtn);
                    Host.SetStatus($"Клавиша для «{part.Label}»: {key}");
                }, () => UpdateKeyButton(fs, idx, keyBtn));
            };
            Grid.SetColumn(keyBtn, 1);
            row.Children.Add(keyBtn);

            var cmd = Ui.Mono(part.Command.Replace("{slot}", fs.Slot.ToString()), 12, "Brush.Accent");
            cmd.VerticalAlignment = VerticalAlignment.Center;
            cmd.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(cmd, 2);
            row.Children.Add(cmd);

            body.Children.Add(row);

            if (part.Command.Contains("{slot}"))
            {
                var slotRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 8, 0, 0) };
                var slotLbl = Ui.Text("Слот хотбара с аптечкой:", 12, "Brush.Muted");
                slotLbl.Margin = new Thickness(0, 0, 8, 0);
                slotLbl.VerticalAlignment = VerticalAlignment.Center;
                slotRow.Children.Add(slotLbl);
                var slotCombo = Ui.Combo(new[] { "1", "2", "3", "4", "5", "6" }, fs.Slot - 1, 70);
                slotCombo.SelectionChanged += (_, _) =>
                {
                    fs.Slot = Math.Clamp(slotCombo.SelectedIndex + 1, 1, 6);
                    cmd.Text = part.Command.Replace("{slot}", fs.Slot.ToString());
                };
                slotRow.Children.Add(slotCombo);
                body.Children.Add(slotRow);
            }
        }

        return Ui.Card(body, 16);
    }

    private static void UpdateKeyButton(FeatureState fs, int idx, Button btn)
    {
        string key = fs.Keys[idx];
        bool empty = string.IsNullOrWhiteSpace(key);
        btn.Content = empty ? "Назначить клавишу" : key;
        btn.Style = Ui.SysStyle(empty ? "Btn.Outline" : "Btn.Secondary");
    }

    // ==================== Свои бинды ====================
    private void AddCustomBind()
    {
        string cmd = _customCmdBox.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(_customKey))
        {
            SetStatus("Сначала назначьте клавишу для своего бинда.", true);
            return;
        }
        if (string.IsNullOrWhiteSpace(cmd))
        {
            SetStatus("Введите консольную команду для своего бинда.", true);
            return;
        }
        if (cmd.Length > 200)
        {
            SetStatus("Команда слишком длинная (максимум 200 символов).", true);
            return;
        }
        if (Host.Settings.CustomBinds.Any(b => string.Equals(b.Key, _customKey, StringComparison.OrdinalIgnoreCase)))
        {
            SetStatus($"Свой бинд на клавишу {_customKey} уже добавлен - удалите старый.", true);
            return;
        }
        Host.Settings.CustomBinds.Add(new CustomBindEntry { Key = _customKey, Command = cmd });
        Host.SaveSettings();
        _customKey = "";
        _customKeyBtn.Content = "Назначить клавишу";
        _customKeyBtn.Style = Ui.SysStyle("Btn.Outline");
        _customCmdBox.Text = "";
        RebuildCustomList();
        SetStatus("Свой бинд добавлен. Нажмите «Записать выбранные бинды в keys.cfg».", false);
    }

    private void RebuildCustomList()
    {
        _customList.Children.Clear();
        var list = Host.Settings.CustomBinds;
        if (list.Count == 0)
        {
            var empty = Ui.Sub("Свои бинды пока не добавлены.");
            empty.Margin = new Thickness(0, 6, 0, 0);
            _customList.Children.Add(empty);
            return;
        }
        for (int i = 0; i < list.Count; i++)
        {
            int idx = i;
            var b = list[i];
            var row = new Grid { Margin = new Thickness(0, 6, 0, 0) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var key = Ui.Mono(b.Key, 12.5, "Brush.Accent", FontWeights.SemiBold);
            Grid.SetColumn(key, 0);
            row.Children.Add(key);
            var cmd = Ui.Mono(b.Command, 12, "Brush.Text");
            cmd.TextWrapping = TextWrapping.Wrap;
            cmd.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(cmd, 1);
            row.Children.Add(cmd);
            var del = Ui.IconBtn("trash", "Удалить бинд", null);
            del.Click += (_, _) =>
            {
                Host.Settings.CustomBinds.RemoveAt(idx);
                Host.SaveSettings();
                RebuildCustomList();
            };
            Grid.SetColumn(del, 2);
            row.Children.Add(del);
            _customList.Children.Add(row);
        }
    }

    // ==================== Запись в keys.cfg ====================
    private void ApplyBinds()
    {
        if (string.IsNullOrEmpty(_rustPath)) { _rustPath = SteamService.FindRustPath(); }
        if (string.IsNullOrEmpty(_rustPath)) { SetStatus("Папка Rust не найдена - проверьте установку игры.", true); return; }

        var binds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();

        foreach (var fs in _states)
        {
            if (!fs.Enabled) continue;
            for (int i = 0; i < fs.Def.Parts.Count; i++)
            {
                string key = fs.Keys[i];
                if (string.IsNullOrWhiteSpace(key))
                {
                    errors.Add($"«{fs.Def.Title}»: не назначена клавиша для «{fs.Def.Parts[i].Label}»");
                    continue;
                }
                string cmd = fs.Def.Parts[i].Command.Replace("{slot}", fs.Slot.ToString());
                if (binds.TryGetValue(key, out var existing) && existing != cmd)
                    errors.Add($"клавиша {key} назначена нескольким биндам: «{existing}» и «{cmd}»");
                else binds[key] = cmd;
            }
        }
        foreach (var cb in Host.Settings.CustomBinds)
        {
            if (string.IsNullOrWhiteSpace(cb.Key) || string.IsNullOrWhiteSpace(cb.Command)) continue;
            if (binds.TryGetValue(cb.Key, out var ex) && ex != cb.Command)
                errors.Add($"свой бинд на {cb.Key} конфликтует с «{ex}»");
            else binds[cb.Key] = cb.Command;
        }
        if (errors.Count > 0)
        {
            SetStatus("Проверьте бинды: " + string.Join("; ", errors.Take(3)), true);
            return;
        }
        if (binds.Count == 0)
        {
            SetStatus("Нет включённых биндов для записи.", true);
            return;
        }

        var (ok, msg) = RustConfigIO.WriteKeysCfg(_rustPath, binds);
        SetStatus(ok ? $"{msg} Записано биндов: {binds.Count}." : msg, !ok);
        Host.SetStatus(msg);
        if (ok) RefreshCurrentBinds();
    }

    private void RefreshCurrentBinds()
    {
        if (string.IsNullOrEmpty(_rustPath)) _rustPath = SteamService.FindRustPath();
        if (string.IsNullOrEmpty(_rustPath))
        {
            _currentBinds.Text = "Папка Rust не найдена - проверьте установку игры.";
            return;
        }
        var binds = RustConfigIO.ReadKeysBinds(_rustPath);
        if (binds.Count == 0)
        {
            _currentBinds.Text = "Файл keys.cfg отсутствует или бинды не заданы.";
            return;
        }
        _currentBinds.Text = string.Join("\n", binds.Take(14)) + (binds.Count > 14 ? $"\n... ещё {binds.Count - 14}" : "");
    }

    private void RollbackKeys()
    {
        if (string.IsNullOrEmpty(_rustPath)) _rustPath = SteamService.FindRustPath();
        if (string.IsNullOrEmpty(_rustPath)) { SetStatus("Папка Rust не найдена.", true); return; }
        var ok = RustConfigIO.RestoreLatestKeysCfg(_rustPath, out var msg);
        SetStatus(msg, !ok);
        Host.SetStatus(msg);
        if (ok) RefreshCurrentBinds();
    }

    private void OpenCfgFolder()
    {
        if (string.IsNullOrEmpty(_rustPath)) _rustPath = SteamService.FindRustPath();
        if (string.IsNullOrEmpty(_rustPath)) return;
        try
        {
            Directory.CreateDirectory(RustConfigIO.CfgDir(_rustPath));
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(RustConfigIO.CfgDir(_rustPath)) { UseShellExecute = true });
        }
        catch (Exception ex) { Host.SetStatus("Не удалось открыть папку: " + ex.Message); }
    }

    private void SetStatus(string text, bool error)
    {
        _statusText.Text = text;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Danger" : "Brush.Success");
    }

    public override void OnActivated()
    {
        if (!_initialized)
        {
            _initialized = true;
            _rustPath = SteamService.FindRustPath();
            RefreshCurrentBinds();
        }
    }
}
