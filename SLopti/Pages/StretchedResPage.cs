namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 3: Растяг экрана (Stretched Res) через средства Windows.</summary>
public class StretchedResPage : PageBase
{
    private readonly TextBlock _currentText;
    private readonly TextBlock _nativeText;
    private readonly TextBlock _statusText;
    private readonly TextBlock _validationText;
    private readonly TextBox _wBox;
    private readonly TextBox _hBox;
    private readonly TextBox _hzBox;
    private readonly CheckBox _autoCheck;
    private readonly Border _restoreHotkeyBadge;

    private static readonly (int w, int h, string tag)[] Presets =
    {
        (1440, 1080, "4:3 FHD"),
        (1280, 1024, "5:4"),
        (1280, 960, "4:3"),
        (1680, 1050, "16:10"),
        (1080, 1080, "1:1")
    };

    public StretchedResPage(MainWindow host) : base(host)
    {
        AddHeader("Растяг экрана (Stretched Res)", "Смена разрешения Windows через EnumDisplaySettings / ChangeDisplaySettingsEx. Файлы Rust не изменяются.");

        // ---- Текущий режим ----
        _currentText = Ui.Mono("-", 22, "Brush.Accent", FontWeights.SemiBold);
        _nativeText = Ui.Mono("-", 13, "Brush.Muted");
        _nativeText.Margin = new Thickness(0, 6, 0, 0);
        _statusText = Ui.Sub("Готово.");
        _statusText.Margin = new Thickness(0, 10, 0, 0);

        var currentBody = new StackPanel();
        currentBody.Children.Add(Ui.Text("ТЕКУЩЕЕ РАЗРЕШЕНИЕ", 10.5, "Brush.Dim", FontWeights.SemiBold));
        _currentText.Margin = new Thickness(0, 4, 0, 0);
        currentBody.Children.Add(_currentText);
        currentBody.Children.Add(_nativeText);
        currentBody.Children.Add(_statusText);
        var note = Ui.Sub("Чтобы картинка растянулась на весь экран, в панели NVIDIA / AMD выберите масштабирование «Полноэкранный режим» (Full-screen), а в Rust - режим «Полный экран» или «Оконный без рамки». SLopti меняет только разрешение рабочего стола.");
        note.Margin = new Thickness(0, 10, 0, 0);
        currentBody.Children.Add(note);
        Add(Ui.Card(currentBody, 16), bottom: 14);

        // ---- Пресеты ----
        var wrap = new WrapPanel();
        foreach (var p in Presets)
        {
            int w = p.w, h = p.h;
            var content = new StackPanel();
            content.Children.Add(Ui.Mono($"{w}×{h}", 14, "Brush.Text", FontWeights.SemiBold));
            content.Children.Add(Ui.Text(p.tag, 11, "Brush.Muted"));
            var btn = new Button
            {
                Style = Ui.SysStyle("Btn.Secondary"),
                Content = content,
                Height = 58,
                Width = 124,
                Margin = new Thickness(0, 0, 8, 8),
                ToolTip = $"Применить {w}×{h}"
            };
            btn.Click += (_, _) => ApplyResolution(w, h, 0, $"пресет {w}×{h}");
            wrap.Children.Add(btn);
        }
        Add(Ui.Section("Пресеты популярных PvP-разрешений (мониторы 16:9)", "Частота выбирается максимальная, поддерживаемая монитором и драйвером.", wrap), bottom: 14);

        // ---- Своё разрешение ----
        var customBody = new StackPanel();
        var row = new WrapPanel();
        _wBox = Ui.Input("1920", "Ширина", 86, mono: true);
        _hBox = Ui.Input("1080", "Высота", 86, mono: true);
        _hzBox = Ui.Input("0", "Гц (0 - макс.)", 86, mono: true);
        row.Children.Add(MakeField("Ширина", _wBox));
        row.Children.Add(MakeField("Высота", _hBox));
        row.Children.Add(MakeField("Гц (0 = макс.)", _hzBox));
        customBody.Children.Add(row);

        var btnRow = Ui.HStack(8);
        var checkBtn = Ui.Btn("Проверить", (_, _) => ValidateCustom(), "Btn.Secondary", "shield");
        var applyBtn = Ui.Btn("Применить", (_, _) => ApplyCustom(), "Btn.Primary", "check");
        btnRow.Children.Add(checkBtn);
        btnRow.Children.Add(applyBtn);
        btnRow.Margin = new Thickness(0, 10, 0, 0);
        customBody.Children.Add(btnRow);

        _validationText = Ui.Sub("");
        _validationText.Margin = new Thickness(0, 8, 0, 0);
        customBody.Children.Add(_validationText);
        Add(Ui.Section("Своё кастомное разрешение (Ширина × Высота × Гц)", "Валидация идёт по списку режимов, которые реально поддерживает видеокарта и монитор.", customBody), bottom: 14);

        // ---- Откат ----
        var safetyBody = new StackPanel();
        var restoreRow = new WrapPanel();
        var restoreBtn = Ui.Btn("Вернуть нативное разрешение", (_, _) => RestoreNative(), "Btn.Secondary", "refresh");
        restoreBtn.Margin = new Thickness(0, 0, 10, 6);
        restoreRow.Children.Add(restoreBtn);
        _restoreHotkeyBadge = Ui.Badge(Host.RestoreHotkeyText, "Brush.Accent", "Brush.AccentSoft", mono: true);
        _restoreHotkeyBadge.Margin = new Thickness(0, 0, 8, 6);
        restoreRow.Children.Add(_restoreHotkeyBadge);
        var restoreHint = Ui.Text("- горячая клавиша мгновенного возврата", 12, "Brush.Muted");
        restoreHint.Margin = new Thickness(0, 0, 8, 6);
        restoreHint.VerticalAlignment = VerticalAlignment.Center;
        restoreRow.Children.Add(restoreHint);
        var changeHotkeyBtn = Ui.Btn("Изменить", (_, _) => ChangeRestoreHotkey(), "Btn.Secondary", "keyboard");
        changeHotkeyBtn.Margin = new Thickness(0, 0, 0, 6);
        restoreRow.Children.Add(changeHotkeyBtn);
        safetyBody.Children.Add(restoreRow);

        _autoCheck = Ui.Check("Автоматически возвращать родное разрешение при закрытии RustClient.exe");
        _autoCheck.IsChecked = Host.Settings.AutoRestoreOnRustClose;
        _autoCheck.Margin = new Thickness(0, 12, 0, 0);
        _autoCheck.Checked += (_, _) => { Host.Settings.AutoRestoreOnRustClose = true; Host.SaveSettings(); };
        _autoCheck.Unchecked += (_, _) => { Host.Settings.AutoRestoreOnRustClose = false; Host.SaveSettings(); };
        safetyBody.Children.Add(_autoCheck);
        Add(Ui.Section("Откат и безопасность", null, safetyBody));
    }

    private static StackPanel MakeField(string label, FrameworkElement input)
    {
        var sp = new StackPanel { Margin = new Thickness(0, 0, 10, 6) };
        var l = Ui.Text(label, 11.5, "Brush.Muted");
        l.Margin = new Thickness(0, 0, 0, 4);
        sp.Children.Add(l);
        sp.Children.Add(input);
        return sp;
    }

    public override void OnActivated()
    {
        EnsureNative();
        RefreshCurrent();
        RefreshHotkeyBadge();
    }

    private void ChangeRestoreHotkey()
    {
        Host.BeginHotkeyCapture((mods, vk) =>
        {
            if (Host.TrySetHotkey(false, mods, vk)) RefreshHotkeyBadge();
        });
    }

    private void RefreshHotkeyBadge()
    {
        if (_restoreHotkeyBadge?.Child is TextBlock tb) tb.Text = Host.RestoreHotkeyText;
    }

    private void EnsureNative()
    {
        var cur = DisplayService.GetCurrent();
        if (cur.Width <= 0) return;
        if (string.IsNullOrEmpty(Host.Settings.NativeWidth))
        {
            Host.Settings.NativeWidth = cur.Width.ToString();
            Host.Settings.NativeHeight = cur.Height.ToString();
            Host.Settings.NativeHz = cur.Hz.ToString();
            Host.SaveSettings();
        }
    }

    private void RefreshCurrent()
    {
        var cur = DisplayService.GetCurrent();
        _currentText.Text = cur.Width > 0 ? $"{cur.Width}×{cur.Height} @ {cur.Hz} Гц" : "не определено";
        if (!string.IsNullOrEmpty(Host.Settings.NativeWidth))
            _nativeText.Text = $"Нативное разрешение: {Host.Settings.NativeWidth}×{Host.Settings.NativeHeight} @ {Host.Settings.NativeHz} Гц";
    }

    private void SetStatus(string text, bool error)
    {
        _statusText.Text = text;
        _statusText.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Warn" : "Brush.Success");
        Host.SetStatus(text);
    }

    private void ApplyResolution(int w, int h, int hz, string source)
    {
        EnsureNative();
        var mode = DisplayService.FindMode(w, h, hz);
        if (mode == null)
        {
            var available = DisplayService.GetModes().Where(m => m.Width == w && m.Height == h).Select(m => m.Hz).Distinct().OrderBy(x => x).ToList();
            string extra = available.Count > 0 ? $" Доступные частоты: {string.Join(", ", available)} Гц." : "";
            SetStatus($"Режим {w}×{h}@{hz} не поддерживается видеокартой/монитором.{extra}", true);
            return;
        }
        var test = DisplayService.TestMode(mode);
        if (!test.supported)
        {
            SetStatus($"Драйвер отклонил режим {mode.Width}×{mode.Height} @ {mode.Hz} Гц (код {test.code}).", true);
            return;
        }
        var (ok, msg, appliedHz) = DisplayService.ApplyMode(mode);
        if (ok)
        {
            Host.StretchedActive = true;
            Host.StretchedHz = appliedHz ?? mode.Hz;
            RefreshCurrent();
            SetStatus($"{char.ToUpper(source[0]) + source.Substring(1)}: {msg}", false);
        }
        else SetStatus(msg, true);
    }

    private bool TryParseCustom(out int w, out int h, out int hz)
    {
        w = h = hz = 0;
        if (!int.TryParse(_wBox.Text.Trim(), out w) || !int.TryParse(_hBox.Text.Trim(), out h))
        {
            _validationText.Text = "Ширина и высота должны быть целыми числами.";
            _validationText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return false;
        }
        string hzText = _hzBox.Text.Trim();
        if (hzText.Length == 0) hzText = "0";
        if (!int.TryParse(hzText, out hz))
        {
            _validationText.Text = "Частота должна быть целым числом (0 - автоматически).";
            _validationText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return false;
        }
        if (w < 640 || w > 7680 || h < 480 || h > 4320 || hz < 0 || hz > 500)
        {
            _validationText.Text = "Допустимый диапазон: ширина 640-7680, высота 480-4320, частота 0-500 Гц.";
            _validationText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return false;
        }
        return true;
    }

    private void ValidateCustom()
    {
        if (!TryParseCustom(out int w, out int h, out int hz)) return;
        var sizes = DisplayService.GetModes().Where(m => m.Width == w && m.Height == h).ToList();
        if (sizes.Count == 0)
        {
            _validationText.Text = $"Видеокарта не сообщает о поддержке {w}×{h}. Такой режим применить нельзя.";
            _validationText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return;
        }
        var freqs = sizes.Select(m => m.Hz).Distinct().OrderBy(x => x).ToList();
        var mode = DisplayService.FindMode(w, h, hz);
        var test = mode != null ? DisplayService.TestMode(mode) : (supported: false, code: -1);
        if (mode != null && test.supported)
        {
            _validationText.Text = $"Режим поддерживается: {w}×{h} @ {mode.Hz} Гц. Доступные частоты: {string.Join(", ", freqs)} Гц.";
            _validationText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Success");
        }
        else
        {
            _validationText.Text = $"Режим {w}×{h}@{hz} не прошёл проверку драйвера. Доступные частоты: {string.Join(", ", freqs)} Гц.";
            _validationText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Warn");
        }
    }

    private void ApplyCustom()
    {
        if (!TryParseCustom(out int w, out int h, out int hz)) return;
        _validationText.Text = "";
        ApplyResolution(w, h, hz, "кастомное разрешение");
    }

    private void RestoreNative()
    {
        if (string.IsNullOrEmpty(Host.Settings.NativeWidth))
        {
            EnsureNative();
            if (string.IsNullOrEmpty(Host.Settings.NativeWidth)) return;
        }
        if (!int.TryParse(Host.Settings.NativeWidth, out int w) || !int.TryParse(Host.Settings.NativeHeight, out int h)) return;
        int.TryParse(Host.Settings.NativeHz, out int hz);
        var mode = DisplayService.FindMode(w, h, hz) ?? new DisplayService.Mode { Index = -1, Width = w, Height = h, Hz = hz };
        var (ok, msg, _) = DisplayService.ApplyMode(mode);
        if (ok)
        {
            Host.StretchedActive = false;
            RefreshCurrent();
            SetStatus("Нативное разрешение восстановлено: " + msg, false);
        }
        else SetStatus(msg, true);
    }
}
