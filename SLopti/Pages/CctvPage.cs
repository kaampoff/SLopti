namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 5: Коды камер (CCTV Station) - справочник кодов для Computer Station.</summary>
public class CctvPage : PageBase
{
    private readonly TextBox _search;
    private readonly ComboBox _location;
    private readonly StackPanel _list;
    private readonly TextBlock _count;
    private readonly StackPanel _customList;
    private readonly TextBox _customName;
    private readonly TextBox _customCode;
    private readonly TextBlock _customStatus;

    public CctvPage(MainWindow host) : base(host)
    {
        AddHeader("Коды камер (CCTV Station)", "Все статические коды камер видеонаблюдения для Computer Station в Rust. Копирование в буфер обмена в один клик.");

        // ---- Поиск и фильтр ----
        var searchRow = new Grid();
        searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        searchRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        _search = Ui.Input("", "Введите код или название точки…");
        _search.Margin = new Thickness(0, 0, 0, 0);
        _search.TextChanged += (_, _) => RebuildList();
        Grid.SetColumn(_search, 0);
        searchRow.Children.Add(_search);
        _location = Ui.Combo(CctvData.Locations, 0, 220);
        _location.SelectionChanged += (_, _) => RebuildList();
        Grid.SetColumn(_location, 2);
        searchRow.Children.Add(_location);

        _count = Ui.Text("", 12, "Brush.Muted");
        _count.Margin = new Thickness(0, 8, 0, 0);

        var searchBody = new StackPanel();
        searchBody.Children.Add(searchRow);
        searchBody.Children.Add(_count);
        Add(Ui.Card(searchBody, 14), bottom: 14);

        // ---- Список кодов ----
        _list = new StackPanel();
        Add(Ui.Section("Коды камер", "Нажмите «Копировать» - код сразу окажется в буфере обмена.", _list), bottom: 14);

        // ---- Динамические коды ----
        var dynBody = new StackPanel();
        var dynText = Ui.Sub(CctvData.DynamicExplanation);
        dynBody.Children.Add(dynText);
        var dynWrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        foreach (var (prefix, name, location) in CctvData.DynamicTemplates)
        {
            string p = prefix;
            var chipContent = new StackPanel { Orientation = Orientation.Horizontal };
            chipContent.Children.Add(Ui.Mono(prefix, 12.5, "Brush.Accent", FontWeights.SemiBold));
            var nm = Ui.Text($"  {name} · {location}", 11.5, "Brush.Muted");
            chipContent.Children.Add(nm);
            var chip = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(9, 5, 9, 5),
                Margin = new Thickness(0, 0, 6, 6),
                Cursor = Cursors.Hand,
                Child = chipContent,
                ToolTip = "Копировать шаблон " + prefix
            };
            chip.SetResourceReference(Border.BackgroundProperty, "Brush.Surface2");
            chip.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            chip.MouseLeftButtonUp += (_, _) => CopyToClipboard(p, null, $"Шаблон {p} скопирован");
            dynWrap.Children.Add(chip);
        }
        dynBody.Children.Add(dynWrap);
        Add(Ui.Section("Динамические коды: подводные лаборатории и ракетная шахта", "Последние 4 цифры генерируются уникально на каждом сервере.", dynBody), bottom: 14);

        // ---- Мои камеры ----
        var custBody = new StackPanel();
        var addRow = new WrapPanel();
        _customName = Ui.Input("", "Название (например, «Дом у озера»)", 230);
        _customName.Margin = new Thickness(0, 0, 8, 6);
        _customCode = Ui.Input("", "Код (например, LAB4821)", 190);
        _customCode.Margin = new Thickness(0, 0, 8, 6);
        var addBtn = Ui.Btn("Добавить", (_, _) => AddCustom(), "Btn.Primary", "plus");
        addBtn.Margin = new Thickness(0, 0, 8, 6);
        addRow.Children.Add(_customName);
        addRow.Children.Add(_customCode);
        addRow.Children.Add(addBtn);
        custBody.Children.Add(addRow);
        _customStatus = Ui.Sub("");
        custBody.Children.Add(_customStatus);
        _customList = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        custBody.Children.Add(_customList);
        Add(Ui.Section("Мои камеры (Custom Codes)", "Личные коды домашних камер или сгенерированные коды подводных лабораторий текущего вайпа. Сохраняются между запусками.", custBody));

        RebuildCustomList();
        RebuildList();
    }

    private void RebuildList()
    {
        if (_list == null) return;
        _list.Children.Clear();

        var all = new List<CameraEntry>();
        foreach (var c in CctvData.Static)
            all.Add(new CameraEntry { Code = c.Code, Name = c.Name, Location = c.Location });
        foreach (var c in Host.Settings.CustomCameras)
            all.Add(new CameraEntry { Code = c.Code, Name = c.Name, Location = "Мои камеры" });

        string q = _search?.Text?.Trim() ?? "";
        string loc = _location?.SelectedItem as string ?? "Все локации";

        var filtered = all.Where(c =>
            (loc == "Все локации" || c.Location == loc) &&
            (q.Length == 0 || c.Code.Contains(q, StringComparison.OrdinalIgnoreCase) || c.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || c.Location.Contains(q, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (_count != null) _count.Text = $"Показано: {filtered.Count} из {all.Count}";

        if (filtered.Count == 0)
        {
            var empty = Ui.Sub("Ничего не найдено. Измените запрос или фильтр локации.");
            empty.Margin = new Thickness(0, 6, 0, 6);
            _list.Children.Add(empty);
            return;
        }

        bool first = true;
        foreach (var c in filtered)
        {
            if (!first) _list.Children.Add(Ui.Divider());
            first = false;

            var row = new Grid { Margin = new Thickness(0, 6, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel();
            var line1 = new StackPanel { Orientation = Orientation.Horizontal };
            var chip = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 3, 8, 3),
                Child = Ui.Mono(c.Code, 12.5, "Brush.Accent", FontWeights.SemiBold)
            };
            chip.SetResourceReference(Border.BackgroundProperty, "Brush.Surface2");
            chip.SetResourceReference(Border.BorderBrushProperty, "Brush.Border");
            line1.Children.Add(chip);
            var name = Ui.Text("  " + c.Name, 12.5, "Brush.Text");
            line1.Children.Add(name);
            left.Children.Add(line1);
            var locText = Ui.Text(c.Location, 11.5, "Brush.Dim");
            locText.Margin = new Thickness(2, 3, 0, 0);
            left.Children.Add(locText);
            Grid.SetColumn(left, 0);
            row.Children.Add(left);

            string code = c.Code;
            var copyBtn = Ui.Btn("Копировать", null, "Btn.Secondary", "copy", 28);
            copyBtn.MinWidth = 112;
            copyBtn.VerticalAlignment = VerticalAlignment.Center;
            copyBtn.Click += (s, _) => CopyToClipboard(code, copyBtn, $"Код {code} скопирован в буфер обмена");
            Grid.SetColumn(copyBtn, 1);
            row.Children.Add(copyBtn);

            _list.Children.Add(row);
        }
    }

    private void CopyToClipboard(string text, Button button, string status)
    {
        bool ok = true;
        try
        {
            Clipboard.SetText(text);
        }
        catch
        {
            try { Clipboard.SetDataObject(text, true); }
            catch { ok = false; }
        }
        Host.SetStatus(ok ? status : "Не удалось скопировать в буфер обмена");

        if (button != null && ok)
        {
            button.Content = "Скопировано";
            button.Style = Ui.SysStyle("Btn.Outline");
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1200) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                button.Content = "Копировать";
                button.Style = Ui.SysStyle("Btn.Secondary");
            };
            timer.Start();
        }
    }

    private void RebuildCustomList()
    {
        _customList.Children.Clear();
        var list = Host.Settings.CustomCameras;
        if (list.Count == 0)
        {
            _customList.Children.Add(Ui.Sub("Свои коды пока не добавлены."));
            return;
        }
        for (int i = 0; i < list.Count; i++)
        {
            int idx = i;
            var c = list[i];
            var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal };
            left.Children.Add(Ui.Mono(c.Code, 12.5, "Brush.Accent", FontWeights.SemiBold));
            var nm = Ui.Text("  " + c.Name, 12.5, "Brush.Text");
            left.Children.Add(nm);
            Grid.SetColumn(left, 0);
            row.Children.Add(left);

            var copy = Ui.Btn("Копировать", null, "Btn.Secondary", "copy", 28);
            copy.MinWidth = 112;
            copy.Margin = new Thickness(8, 0, 6, 0);
            copy.Click += (_, _) => CopyToClipboard(c.Code, copy, $"Код {c.Code} скопирован в буфер обмена");
            Grid.SetColumn(copy, 1);
            row.Children.Add(copy);

            var del = Ui.IconBtn("trash", "Удалить", null);
            del.Click += (_, _) =>
            {
                Host.Settings.CustomCameras.RemoveAt(idx);
                Host.SaveSettings();
                RebuildCustomList();
                RebuildList();
            };
            Grid.SetColumn(del, 2);
            row.Children.Add(del);

            _customList.Children.Add(row);
        }
    }

    private void AddCustom()
    {
        string name = _customName.Text?.Trim() ?? "";
        string code = _customCode.Text?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(code))
        {
            _customStatus.Text = "Введите код камеры.";
            _customStatus.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return;
        }
        if (code.Length > 40)
        {
            _customStatus.Text = "Код слишком длинный (максимум 40 символов).";
            _customStatus.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Danger");
            return;
        }
        if (string.IsNullOrWhiteSpace(name)) name = "Моя камера";
        Host.Settings.CustomCameras.Add(new CameraEntry { Code = code, Name = name, Location = "Мои камеры" });
        Host.SaveSettings();
        _customName.Text = "";
        _customCode.Text = "";
        _customStatus.Text = $"Камера «{name}» ({code}) добавлена.";
        _customStatus.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Success");
        RebuildCustomList();
        RebuildList();
    }
}
