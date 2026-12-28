namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using SLopti.Core;

/// <summary>Вкладка 4: Прицел (Crosshair X Style) - конструктор click-through оверлея.</summary>
public class CrosshairPage : PageBase
{
    private readonly CrosshairSettings _s;
    private CrosshairOverlayWindow _overlay;
    private readonly CrosshairPreview _preview;
    private readonly Dictionary<CrosshairType, ToggleButton> _typeChips = new();
    private readonly Dictionary<string, (Slider slider, TextBlock value)> _sliders = new();
    private readonly List<(string hex, Button btn)> _swatches = new();
    private readonly ToggleSwitch _overlaySwitch;
    private readonly TextBlock _overlayStatus;
    private TextBlock _hotkeyValue;
    private TextBlock _hotkeyHint;
    private readonly TextBlock _saveStatus;
    private readonly TextBox _nameBox;
    private readonly TextBox _codeBox;
    private readonly ComboBox _presetCombo;
    private readonly DispatcherTimer _saveTimer;
    private bool _syncing;
    private bool _updatingOverlay;

    private static readonly (CrosshairType type, string title)[] TypeDefs =
    {
        (CrosshairType.Cross, "Крест"),
        (CrosshairType.TCross, "Т-образный"),
        (CrosshairType.Dot, "Точка"),
        (CrosshairType.Circle, "Круг"),
        (CrosshairType.Chevron, "Шеврон"),
        (CrosshairType.Combo, "Комбо: круг + крест")
    };

    private static readonly (string hex, string name)[] Palette =
    {
        ("#FFFFFFFF", "Белый"),
        ("#FFD95338", "Ржаво-оранжевый SLopti"),
        ("#FFEF4444", "Красный"),
        ("#FF22C55E", "Зелёный"),
        ("#FFFACC15", "Жёлтый"),
        ("#FF22D3EE", "Голубой"),
        ("#FFE879F9", "Пурпурный"),
        ("#FF000000", "Чёрный")
    };

    public CrosshairPage(MainWindow host) : base(host)
    {
        _s = CrosshairSettings.FromCode(host.Settings.CrosshairCurrent);

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            Host.Settings.CrosshairCurrent = _s.ToCode();
            Host.SaveSettings();
        };

        AddHeader("Прицел (Crosshair X Style)", "Полноценный конструктор оверлея: прозрачное click-through окно поверх всех окон Windows. Не читает память и не взаимодействует с RustClient.exe.");

        var columns = new Grid();
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(500) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        columns.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        Add(columns);

        var left = new StackPanel();
        Grid.SetColumn(left, 0);
        columns.Children.Add(left);

        var right = new StackPanel();
        Grid.SetColumn(right, 2);
        columns.Children.Add(right);

        // ============ ЛЕВАЯ КОЛОНКА ============
        // Тип
        var typeWrap = new WrapPanel();
        foreach (var (type, title) in TypeDefs)
        {
            var t = type;
            var chip = new ToggleButton { Style = Ui.SysStyle("Chip.Toggle"), Content = title, IsChecked = _s.Type == t };
            chip.Click += (_, _) => { _s.Type = t; UpdateTypeChips(); Refresh(); };
            _typeChips[t] = chip;
            typeWrap.Children.Add(chip);
        }
        left.Children.Add(Ui.Section("Тип прицела", null, typeWrap));

        // Геометрия
        var geo = new StackPanel();
        AddSlider(geo, "Длина линий", 0, 40, _s.Length, 0.5, v => { _s.Length = v; Refresh(); });
        AddSlider(geo, "Толщина", 1, 10, _s.Thickness, 0.5, v => { _s.Thickness = v; Refresh(); });
        AddSlider(geo, "Центральный зазор", 0, 30, _s.Gap, 0.5, v => { _s.Gap = v; Refresh(); });
        AddSlider(geo, "Размер точки", 1, 10, _s.DotSize, 0.5, v => { _s.DotSize = v; Refresh(); });
        AddSlider(geo, "Толщина обводки", 0.5, 4, _s.OutlineThickness, 0.5, v => { _s.OutlineThickness = v; Refresh(); });
        AddSlider(geo, "Прозрачность, %", 10, 100, _s.Opacity * 100, 1, v => { _s.Opacity = v / 100.0; Refresh(); });
        var gs = Ui.Divider(); geo.Children.Add(gs);
        AddToggleRow(geo, "Центральная точка", _s.CenterDot, v => { _s.CenterDot = v; Refresh(); });
        AddToggleRow(geo, "Чёрная обводка", _s.Outline, v => { _s.Outline = v; Refresh(); });
        AddToggleRow(geo, "Скруглённые края", _s.Rounding > 0.5, v => { _s.Rounding = v ? 1 : 0; Refresh(); });
        var geoCard = Ui.Section("Геометрия", null, geo);
        geoCard.Margin = new Thickness(0, 14, 0, 0);
        left.Children.Add(geoCard);

        // Смещение и цвет
        var offset = new StackPanel();
        AddSlider(offset, "Смещение по X, px", -100, 100, _s.OffsetX, 1, v => { _s.OffsetX = v; Refresh(); });
        AddSlider(offset, "Смещение по Y, px", -100, 100, _s.OffsetY, 1, v => { _s.OffsetY = v; Refresh(); });
        var swWrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var (hex, name) in Palette)
        {
            var b = new Button
            {
                Width = 26,
                Height = 26,
                Margin = new Thickness(0, 0, 6, 6),
                ToolTip = name,
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = new SolidColorBrush(CrosshairSettings.ParseColor(hex)),
                BorderThickness = new Thickness(2),
                FocusVisualStyle = null
            };
            b.Template = MakeSwatchTemplate();
            b.Click += (_, _) => { _s.ColorHex = hex; UpdateSwatches(); Refresh(); };
            swWrap.Children.Add(b);
            _swatches.Add((hex, b));
        }
        offset.Children.Add(Ui.Text("Цвет прицела", 12.5, "Brush.Muted"));
        offset.Children.Add(swWrap);
        var offCard = Ui.Section("Смещение и цвет", "Смещение задаётся в пикселях от центра основного экрана.", offset);
        offCard.Margin = new Thickness(0, 14, 0, 0);
        left.Children.Add(offCard);

        // Пресеты и экспорт
        var presets = new StackPanel();
        _presetCombo = Ui.Combo(Array.Empty<string>(), 0);
        _presetCombo.Margin = new Thickness(0, 0, 0, 8);
        presets.Children.Add(_presetCombo);
        var presetBtns = new WrapPanel();
        var bLoad = Ui.Btn("Загрузить", (_, _) => LoadPreset(), "Btn.Secondary", "folder");
        var bSave = Ui.Btn("Сохранить", (_, _) => SavePreset(), "Btn.Primary", "check");
        var bDel = Ui.Btn("Удалить", (_, _) => DeletePreset(), "Btn.Secondary", "trash");
        foreach (var b in new[] { bLoad, bSave, bDel }) { b.Margin = new Thickness(0, 0, 6, 6); presetBtns.Children.Add(b); }
        presets.Children.Add(presetBtns);

        _nameBox = Ui.Input("", "Название пресета", 500);
        _nameBox.Margin = new Thickness(0, 4, 0, 10);
        presets.Children.Add(_nameBox);

        presets.Children.Add(Ui.Text("Код настроек (экспорт / импорт)", 12, "Brush.Muted"));
        _codeBox = Ui.Input("", "Вставьте код SLX1;... и нажмите «Импорт»", 500, mono: true);
        _codeBox.Margin = new Thickness(0, 4, 0, 8);
        presets.Children.Add(_codeBox);
        var codeBtns = new WrapPanel();
        var bExport = Ui.Btn("Экспорт", (_, _) => { _codeBox.Text = _s.ToCode(); SetSaveStatus("Код настроек сформирован - скопируйте его.", false); }, "Btn.Secondary", "copy");
        var bImport = Ui.Btn("Импорт", (_, _) => ImportCode(), "Btn.Secondary", "download");
        foreach (var b in new[] { bExport, bImport }) { b.Margin = new Thickness(0, 0, 6, 6); codeBtns.Children.Add(b); }
        presets.Children.Add(codeBtns);

        _saveStatus = Ui.Sub("");
        _saveStatus.Margin = new Thickness(0, 2, 0, 0);
        presets.Children.Add(_saveStatus);
        var preCard = Ui.Section("Пресеты и экспорт", "Неограниченное число пресетов. Компактный код удобно хранить в заметках.", presets);
        preCard.Margin = new Thickness(0, 14, 0, 0);
        left.Children.Add(preCard);

        // Управление
        var ctrl = new StackPanel();
        var swRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        swRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        swRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        swRow.Children.Add(Ui.Text("Показывать прицел поверх всех окон", 12.5, "Brush.Text"));
        _overlaySwitch = new ToggleSwitch { IsChecked = false, VerticalAlignment = VerticalAlignment.Center };
        _overlaySwitch.CheckedChanged += (_, _) => { if (!_updatingOverlay) SetOverlayEnabled(_overlaySwitch.IsChecked); };
        Grid.SetColumn(_overlaySwitch, 1);
        swRow.Children.Add(_overlaySwitch);
        ctrl.Children.Add(swRow);

        // Настройка горячей клавиши включения прицела
        var hkRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
        var hkTitle = Ui.Text("Глобальная горячая клавиша:", 12.5, "Brush.Text");
        hkTitle.Margin = new Thickness(0, 0, 8, 0);
        hkTitle.VerticalAlignment = VerticalAlignment.Center;
        hkRow.Children.Add(hkTitle);
        _hotkeyValue = Ui.Mono(Host.OverlayHotkeyText, 12, "Brush.Accent", FontWeights.SemiBold);
        _hotkeyValue.Margin = new Thickness(0, 0, 8, 0);
        _hotkeyValue.VerticalAlignment = VerticalAlignment.Center;
        hkRow.Children.Add(_hotkeyValue);
        var hkChange = Ui.Btn("Изменить", (_, _) => ChangeHotkey(), "Btn.Secondary", "keyboard");
        hkRow.Children.Add(hkChange);
        ctrl.Children.Add(hkRow);

        _overlayStatus = Ui.Sub(OverlayStatusText(false));
        ctrl.Children.Add(_overlayStatus);
        _hotkeyHint = Ui.Sub(HotkeyHintText());
        _hotkeyHint.Margin = new Thickness(0, 8, 0, 0);
        ctrl.Children.Add(_hotkeyHint);
        var ctrlCard = Ui.Section("Управление", null, ctrl);
        ctrlCard.Margin = new Thickness(0, 14, 0, 0);
        left.Children.Add(ctrlCard);

        // ============ ПРАВАЯ КОЛОНКА: ПРЕВЬЮ ============
        var previewBody = new StackPanel();
        var previewBorder = new Border
        {
            Height = 330,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(1),
            ClipToBounds = true
        };
        previewBorder.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
        _preview = new CrosshairPreview { Settings = _s, BackgroundMode = 0 };
        previewBorder.Child = _preview;
        previewBody.Children.Add(previewBorder);

        previewBody.Children.Add(Ui.Text("Фон превью", 12, "Brush.Muted"));
        var biomeWrap = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        var biomes = new[] { "Яркое небо", "Снежный биом", "Тёмный лес / ночь", "Стена МВК" };
        var biomeChips = new List<ToggleButton>();
        for (int i = 0; i < biomes.Length; i++)
        {
            int idx = i;
            var chip = new ToggleButton { Style = Ui.SysStyle("Chip.Toggle"), Content = biomes[i], IsChecked = i == 0 };
            chip.Click += (_, _) =>
            {
                foreach (var c in biomeChips) c.IsChecked = c == chip;
                _preview.BackgroundMode = idx;
                _preview.InvalidateVisual();
            };
            biomeChips.Add(chip);
            biomeWrap.Children.Add(chip);
        }
        previewBody.Children.Add(biomeWrap);

        var previewNote = Ui.Sub("Превью показывает прицел в центре с учётом смещения. На экране оверлей закрепляется по центру основного монитора.");
        previewNote.Margin = new Thickness(0, 10, 0, 0);
        previewBody.Children.Add(previewNote);
        right.Children.Add(Ui.Card(previewBody, 16));

        // Дополнительно: превью в тёмной теме / размеры
        var infoBody = new StackPanel();
        infoBody.Children.Add(Ui.Sub("Параметры сохраняются автоматически. При следующем запуске SLopti прицел восстановится, если был включён."));
        var infoCard = Ui.Card(infoBody, 16);
        infoCard.Margin = new Thickness(0, 14, 0, 0);
        right.Children.Add(infoCard);

        UpdateTypeChips();
        UpdateSwatches();
        RefreshPresetCombo();
    }

    // ---------- Вспомогательные конструкторы ----------
    private static ControlTemplate MakeSwatchTemplate()
    {
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        template.VisualTree = border;
        return template;
    }

    private void AddSlider(StackPanel parent, string label, double min, double max, double value, double step, Action<double> onChanged)
    {
        var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
        var lbl = Ui.Text(label, 12.5, "Brush.Muted");
        Grid.SetColumn(lbl, 0); g.Children.Add(lbl);

        var sl = new Slider
        {
            Style = Ui.SysStyle("Slider.Dark"),
            Minimum = min,
            Maximum = max,
            SmallChange = step,
            LargeChange = step,
            TickFrequency = step,
            IsSnapToTickEnabled = step > 0,
            Value = Math.Clamp(value, min, max),
            Margin = new Thickness(8, 0, 8, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(sl, 1); g.Children.Add(sl);
        var val = Ui.Mono(sl.Value.ToString("0.##"), 12, "Brush.Text");
        val.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(val, 2); g.Children.Add(val);

        sl.ValueChanged += (_, _) =>
        {
            val.Text = sl.Value.ToString("0.##");
            if (_syncing) return;
            onChanged(sl.Value);
        };
        _sliders[label] = (sl, val);
        parent.Children.Add(g);
    }

    private void AddToggleRow(StackPanel parent, string label, bool value, Action<bool> onChanged)
    {
        var g = new Grid { Margin = new Thickness(0, 7, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        g.Children.Add(Ui.Text(label, 12.5, "Brush.Text"));
        var sw = new ToggleSwitch { IsChecked = value, VerticalAlignment = VerticalAlignment.Center };
        sw.CheckedChanged += (_, _) => { if (!_syncing) onChanged(sw.IsChecked); };
        Grid.SetColumn(sw, 1);
        g.Children.Add(sw);
        _toggles[label] = sw;
        parent.Children.Add(g);
    }

    private readonly Dictionary<string, ToggleSwitch> _toggles = new();

    private void UpdateTypeChips()
    {
        foreach (var kv in _typeChips) kv.Value.IsChecked = kv.Key == _s.Type;
    }

    private void UpdateSwatches()
    {
        foreach (var (hex, btn) in _swatches)
        {
            bool isSel = string.Equals(hex, _s.ColorHex, StringComparison.OrdinalIgnoreCase);
            btn.SetResourceReference(Control.BorderBrushProperty, isSel ? "Brush.Accent" : "Brush.BorderStrong");
        }
    }

    private void SyncControlsFromSettings()
    {
        _syncing = true;
        try
        {
            UpdateTypeChips();
            SetSlider("Длина линий", _s.Length);
            SetSlider("Толщина", _s.Thickness);
            SetSlider("Центральный зазор", _s.Gap);
            SetSlider("Размер точки", _s.DotSize);
            SetSlider("Толщина обводки", _s.OutlineThickness);
            SetSlider("Прозрачность, %", _s.Opacity * 100);
            SetSlider("Смещение по X, px", _s.OffsetX);
            SetSlider("Смещение по Y, px", _s.OffsetY);
            if (_toggles.TryGetValue("Центральная точка", out var t1)) t1.IsChecked = _s.CenterDot;
            if (_toggles.TryGetValue("Чёрная обводка", out var t2)) t2.IsChecked = _s.Outline;
            if (_toggles.TryGetValue("Скруглённые края", out var t3)) t3.IsChecked = _s.Rounding > 0.5;
            UpdateSwatches();
        }
        finally { _syncing = false; }
    }

    private void SetSlider(string label, double v)
    {
        if (!_sliders.TryGetValue(label, out var pair)) return;
        pair.slider.Value = Math.Clamp(v, pair.slider.Minimum, pair.slider.Maximum);
        pair.value.Text = pair.slider.Value.ToString("0.##");
    }

    private void Refresh()
    {
        _preview.InvalidateVisual();
        if (_overlay != null) _overlay.UpdateVisual();
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    // ---------- Пресеты и код ----------
    private void RefreshPresetCombo(string selectName = null)
    {
        _presetCombo.Items.Clear();
        foreach (var p in Host.Settings.CrosshairPresets) _presetCombo.Items.Add(p.Name);
        if (_presetCombo.Items.Count > 0)
        {
            int idx = selectName != null ? _presetCombo.Items.IndexOf(selectName) : 0;
            _presetCombo.SelectedIndex = Math.Max(0, idx);
        }
    }

    private void SavePreset()
    {
        string name = _nameBox.Text?.Trim() ?? "";
        if (string.IsNullOrEmpty(name)) name = "Пресет " + (Host.Settings.CrosshairPresets.Count + 1);
        var existing = Host.Settings.CrosshairPresets.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing != null) existing.Code = _s.ToCode();
        else Host.Settings.CrosshairPresets.Add(new CrosshairPreset { Name = name, Code = _s.ToCode() });
        Host.SaveSettings();
        RefreshPresetCombo(name);
        SetSaveStatus($"Пресет «{name}» сохранён.", false);
        Host.SetStatus($"Пресет прицела «{name}» сохранён.");
    }

    private void LoadPreset()
    {
        int idx = _presetCombo.SelectedIndex;
        if (idx < 0 || idx >= Host.Settings.CrosshairPresets.Count) { SetSaveStatus("Выберите пресет в списке.", true); return; }
        var p = Host.Settings.CrosshairPresets[idx];
        ApplyCode(p.Code);
        _nameBox.Text = p.Name;
        SetSaveStatus($"Пресет «{p.Name}» загружен.", false);
    }

    private void DeletePreset()
    {
        int idx = _presetCombo.SelectedIndex;
        if (idx < 0 || idx >= Host.Settings.CrosshairPresets.Count) { SetSaveStatus("Выберите пресет для удаления.", true); return; }
        var name = Host.Settings.CrosshairPresets[idx].Name;
        Host.Settings.CrosshairPresets.RemoveAt(idx);
        Host.SaveSettings();
        RefreshPresetCombo();
        SetSaveStatus($"Пресет «{name}» удалён.", false);
    }

    private void ImportCode()
    {
        var text = _codeBox.Text?.Trim() ?? "";
        if (!text.StartsWith("SLX1", StringComparison.OrdinalIgnoreCase))
        {
            SetSaveStatus("Некорректный код: строка должна начинаться с SLX1;", true);
            return;
        }
        ApplyCode(text);
        SetSaveStatus("Настройки импортированы из кода.", false);
    }

    private void ApplyCode(string code)
    {
        var parsed = CrosshairSettings.FromCode(code);
        _s.Type = parsed.Type;
        _s.Length = parsed.Length;
        _s.Thickness = parsed.Thickness;
        _s.Gap = parsed.Gap;
        _s.Rounding = parsed.Rounding;
        _s.CenterDot = parsed.CenterDot;
        _s.DotSize = parsed.DotSize;
        _s.Outline = parsed.Outline;
        _s.OutlineThickness = parsed.OutlineThickness;
        _s.Opacity = parsed.Opacity;
        _s.OffsetX = parsed.OffsetX;
        _s.OffsetY = parsed.OffsetY;
        _s.ColorHex = parsed.ColorHex;
        SyncControlsFromSettings();
        Refresh();
    }

    private void SetSaveStatus(string text, bool error)
    {
        _saveStatus.Text = text;
        _saveStatus.SetResourceReference(TextBlock.ForegroundProperty, error ? "Brush.Danger" : "Brush.Success");
    }

    // ---------- Оверлей ----------
    public void ToggleOverlay()
    {
        SetOverlayEnabled(_overlay == null);
    }

    public void SetOverlayEnabled(bool on)
    {
        if (_updatingOverlay) return;
        _updatingOverlay = true;
        try
        {
            if (on)
            {
                if (_overlay == null)
                {
                    _overlay = new CrosshairOverlayWindow(_s);
                    _overlay.Show();
                }
                else _overlay.UpdateVisual();
            }
            else
            {
                if (_overlay != null)
                {
                    _overlay.Close();
                    _overlay = null;
                }
            }
            _overlaySwitch.IsChecked = on;
            Host.Settings.CrosshairEnabled = on;
            Host.SaveSettings();
            _overlayStatus.Text = OverlayStatusText(on);
            _overlayStatus.SetResourceReference(TextBlock.ForegroundProperty, on ? "Brush.Success" : "Brush.Muted");
            Host.SetStatus(on ? $"Оверлей прицела включён ({Host.OverlayHotkeyText} - выключить)" : "Оверлей прицела выключен");
        }
        catch (Exception ex)
        {
            Host.SetStatus("Ошибка оверлея: " + ex.Message);
        }
        finally { _updatingOverlay = false; }
    }

    public void RestoreState()
    {
        if (Host.Settings.CrosshairEnabled) SetOverlayEnabled(true);
    }

    public void Shutdown()
    {
        try
        {
            if (_overlay != null) { _overlay.Close(); _overlay = null; }
        }
        catch { }
    }

    private string OverlayStatusText(bool on) => on
        ? $"Прицел включён. {Host.OverlayHotkeyText} - выключить."
        : $"Прицел выключен. {Host.OverlayHotkeyText} - включить.";

    private string HotkeyHintText() =>
        $"Глобальная горячая клавиша {Host.OverlayHotkeyText} (RegisterHotKey) работает из любого приложения. Окно оверлея: Topmost, WS_EX_TRANSPARENT + WS_EX_LAYERED, click-through.";

    private void ChangeHotkey()
    {
        Host.BeginHotkeyCapture((mods, vk) =>
        {
            if (Host.TrySetHotkey(true, mods, vk)) RefreshHotkeyTexts();
        });
    }

    private void RefreshHotkeyTexts()
    {
        if (_hotkeyValue != null) _hotkeyValue.Text = Host.OverlayHotkeyText;
        if (_hotkeyHint != null) _hotkeyHint.Text = HotkeyHintText();
        if (_overlayStatus != null) _overlayStatus.Text = OverlayStatusText(_overlay != null);
    }
}

/// <summary>Контрол превью с переключаемыми фонами биомов.</summary>
public class CrosshairPreview : FrameworkElement
{
    public CrosshairSettings Settings { get; set; }
    public int BackgroundMode { get; set; }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w <= 0 || h <= 0) return;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));

        switch (BackgroundMode)
        {
            case 0: DrawBrightSky(dc, w, h); break;
            case 1: DrawSnow(dc, w, h); break;
            case 2: DrawNightForest(dc, w, h); break;
            default: DrawArmoredWall(dc, w, h); break;
        }

        if (Settings != null)
        {
            var center = new Point(w / 2 + Settings.OffsetX, h / 2 + Settings.OffsetY);
            CrosshairRenderer.Draw(dc, Settings, center);
        }
    }

    private static SolidColorBrush B(byte r, byte g, byte b) => new(Color.FromRgb(r, g, b));

    private static void DrawBrightSky(DrawingContext dc, double w, double h)
    {
        dc.DrawRectangle(B(134, 179, 217), null, new Rect(0, 0, w, h));
        var cloud = B(216, 232, 244);
        dc.DrawEllipse(cloud, null, new Point(w * 0.2, h * 0.22), 40, 13);
        dc.DrawEllipse(cloud, null, new Point(w * 0.28, h * 0.2), 26, 12);
        dc.DrawEllipse(cloud, null, new Point(w * 0.72, h * 0.16), 48, 14);
        dc.DrawEllipse(cloud, null, new Point(w * 0.62, h * 0.14), 24, 10);
        dc.DrawEllipse(cloud, null, new Point(w * 0.55, h * 0.78), 30, 9);
        dc.DrawRectangle(B(110, 156, 196), null, new Rect(0, h * 0.88, w, h * 0.12));
    }

    private static void DrawSnow(DrawingContext dc, double w, double h)
    {
        dc.DrawRectangle(B(221, 231, 238), null, new Rect(0, 0, w, h));
        dc.DrawEllipse(B(197, 212, 222), null, new Point(w * 0.5, h * 1.08), w * 0.85, h * 0.34);
        var snowLine = new Pen(B(190, 205, 216), 1);
        dc.DrawLine(snowLine, new Point(0, h * 0.42), new Point(w, h * 0.36));
        dc.DrawLine(snowLine, new Point(0, h * 0.74), new Point(w, h * 0.7));
        var dot = B(240, 246, 250);
        var rnd = new Random(7);
        for (int i = 0; i < 40; i++)
            dc.DrawEllipse(dot, null, new Point(rnd.NextDouble() * w, rnd.NextDouble() * h), 1.6, 1.6);
        // тёмная ель для контраста
        var tree = B(58, 82, 70);
        dc.DrawEllipse(tree, null, new Point(w * 0.2, h * 0.8), 22, 46);
        dc.DrawEllipse(tree, null, new Point(w * 0.82, h * 0.72), 16, 36);
    }

    private static void DrawNightForest(DrawingContext dc, double w, double h)
    {
        dc.DrawRectangle(B(14, 20, 24), null, new Rect(0, 0, w, h));
        dc.DrawRectangle(B(20, 30, 35), null, new Rect(0, h * 0.72, w, h * 0.28));
        var moon = B(196, 212, 220);
        dc.DrawEllipse(moon, null, new Point(w * 0.8, h * 0.18), 16, 16);
        dc.DrawEllipse(B(14, 20, 24), null, new Point(w * 0.84, h * 0.15), 12, 12);
        var tree = B(26, 42, 48);
        foreach (double x in new[] { 0.08, 0.18, 0.3, 0.7, 0.88 })
        {
            double tx = w * x;
            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(new Point(tx - 26, h * 0.86), true, true);
                ctx.LineTo(new Point(tx, h * 0.48), true, true);
                ctx.LineTo(new Point(tx + 26, h * 0.86), true, true);
            }
            dc.DrawGeometry(tree, null, g);
        }
    }

    private static void DrawArmoredWall(DrawingContext dc, double w, double h)
    {
        dc.DrawRectangle(B(91, 98, 93), null, new Rect(0, 0, w, h));
        var grid = new Pen(B(74, 81, 76), 1.5);
        for (double y = 0; y < h; y += 56) dc.DrawLine(grid, new Point(0, y), new Point(w, y));
        for (double x = 0; x < w; x += 84) dc.DrawLine(grid, new Point(x, 0), new Point(x, h));
        var rivet = B(110, 118, 112);
        for (double y = 28; y < h; y += 56)
            for (double x = 20; x < w; x += 84)
                dc.DrawEllipse(rivet, null, new Point(x, y), 3, 3);
        dc.DrawRectangle(B(70, 76, 72), null, new Rect(w * 0.55, h * 0.25, w * 0.3, h * 0.12));
    }
}
