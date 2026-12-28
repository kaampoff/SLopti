namespace SLopti.Pages;

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 6: Калькулятор рейда (взрывчатка и ресурсы).</summary>
public class RaidCalcPage : PageBase
{
    private readonly List<(RaidData.Target target, RaidData.Material mat, int qty)> _items = new();
    private readonly ComboBox _targetCombo;
    private readonly ComboBox _matCombo;
    private readonly TextBox _qtyBox;
    private readonly StackPanel _listPanel;
    private readonly TextBlock _emptyText;
    private readonly StackPanel _explosivePanel;
    private readonly StackPanel _resourcePanel;
    private readonly ComboBox _resourceExplosive;
    private readonly TextBlock _statusText;

    public RaidCalcPage(MainWindow host) : base(host)
    {
        AddHeader("Калькулятор рейда (взрывчатка)", "Конструктор целей: прочность по материалам и точный расчёт C4, ракет, HV-ракет, сачелей, бобовок и разрывных 5.56 + сводка ресурсов.");

        // ---- Добавление цели ----
        var addRow = new WrapPanel();
        _targetCombo = Ui.Combo(RaidData.TargetNames, 0, 280);
        _targetCombo.Margin = new Thickness(0, 0, 8, 6);
        _matCombo = Ui.Combo(RaidData.MaterialNames, 2, 150);
        _matCombo.Margin = new Thickness(0, 0, 8, 6);
        _qtyBox = Ui.Input("1", "Количество", 70, mono: true);
        _qtyBox.Margin = new Thickness(0, 0, 8, 6);
        var addBtn = Ui.Btn("Добавить в список", (_, _) => AddItem(), "Btn.Primary", "plus");
        addBtn.Margin = new Thickness(0, 0, 8, 6);
        addRow.Children.Add(_targetCombo);
        addRow.Children.Add(_matCombo);
        addRow.Children.Add(_qtyBox);
        addRow.Children.Add(addBtn);
        Add(Ui.Card(addRow, 14), bottom: 14);

        // ---- Список целей ----
        _listPanel = new StackPanel();
        _emptyText = Ui.Sub("Список пуст. Добавьте первую цель — расчёт появится ниже.");
        _listPanel.Children.Add(_emptyText);
        Add(Ui.Section("Цели рейда", null, _listPanel), bottom: 14);

        // ---- Таблица взрывчатки ----
        _explosivePanel = new StackPanel();
        Add(Ui.Section("Необходимая взрывчатка", "Количество округляется вверх до целого. Урон указан по строениям (hard side).", _explosivePanel), bottom: 14);

        // ---- Ресурсы ----
        var resBody = new StackPanel();
        var selRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        selRow.Children.Add(Ui.Text("Считать ресурсы для: ", 12.5, "Brush.Muted"));
        _resourceExplosive = Ui.Combo(RaidData.Explosives.Select(e => e.Name), 0, 240);
        selRow.Children.Add(_resourceExplosive);
        _resourceExplosive.SelectionChanged += (_, _) => { if (IsLoaded || _resourcePanel != null) UpdateSummary(); };
        resBody.Children.Add(selRow);
        _resourcePanel = new StackPanel();
        resBody.Children.Add(_resourcePanel);
        _statusText = Ui.Sub("Ресурсы округлены вверх: крафт всегда целыми единицами.");
        _statusText.Margin = new Thickness(0, 8, 0, 0);
        resBody.Children.Add(_statusText);
        Add(Ui.Section("Итоговая сводка ресурсов", "Сера · Порох · Уголь · ТНК (ткань) · Металл · Микросхемы (теххлам)", resBody), bottom: 14);

        var note = Ui.Sub("Прочность целей и стоимость крафта соответствуют актуальной на момент релиза таблице Rust. Стены, фундаменты и потолки считаются по одной таблице прочности.");
        Add(Ui.Card(note, 14));

        Rebuild();
    }

    private void AddItem()
    {
        if (!int.TryParse(_qtyBox.Text.Trim(), out int qty) || qty < 1 || qty > 999)
        {
            Host.SetStatus("Количество должно быть целым числом от 1 до 999.");
            _qtyBox.Text = "1";
            return;
        }
        _items.Add(((RaidData.Target)Math.Max(0, _targetCombo.SelectedIndex), (RaidData.Material)Math.Max(0, _matCombo.SelectedIndex), qty));
        Rebuild();
        Host.SetStatus($"Цель добавлена: {RaidData.TargetNames[_targetCombo.SelectedIndex]} · {RaidData.MaterialNames[_matCombo.SelectedIndex]} ×{qty}");
    }

    private void Rebuild()
    {
        // Список целей
        _listPanel.Children.Clear();
        if (_items.Count == 0)
        {
            _listPanel.Children.Add(_emptyText);
        }
        else
        {
            for (int i = 0; i < _items.Count; i++)
            {
                int idx = i;
                var it = _items[i];
                int hp = RaidData.GetHp(it.target, it.mat);
                var row = new Grid { Margin = new Thickness(0, 5, 0, 5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var left = new StackPanel { Orientation = Orientation.Horizontal };
                left.Children.Add(Ui.Text($"{RaidData.TargetNames[(int)it.target]} · {RaidData.MaterialNames[(int)it.mat]} ×{it.qty}", 12.5, "Brush.Text"));
                var hpText = Ui.Mono($"  ·  {hp} HP", 12, "Brush.Dim");
                left.Children.Add(hpText);
                Grid.SetColumn(left, 0);
                row.Children.Add(left);

                var remove = Ui.IconBtn("close", "Убрать цель", null);
                remove.Click += (_, _) => { _items.RemoveAt(idx); Rebuild(); };
                Grid.SetColumn(remove, 1);
                row.Children.Add(remove);

                _listPanel.Children.Add(row);
                if (i < _items.Count - 1) _listPanel.Children.Add(Ui.Divider());
            }
        }

        // Взрывчатка
        _explosivePanel.Children.Clear();
        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        double[] widths = { 170, 68, 68, 68, 68, 52, 66, 66 };
        string[] titles = { "ТИП", "КОЛ-ВО", "СЕРА", "ПОРОХ", "УГОЛЬ", "ТНК", "МЕТАЛЛ", "МИКРОСХ." };
        for (int c = 0; c < widths.Length; c++)
        {
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[c]) });
            var t = Ui.Text(titles[c], 10.5, "Brush.Dim", FontWeights.SemiBold);
            if (c > 0) t.Margin = new Thickness(4, 0, 0, 0);
            Grid.SetColumn(t, c);
            header.Children.Add(t);
        }
        _explosivePanel.Children.Add(header);
        _explosivePanel.Children.Add(Ui.Divider());

        if (_items.Count == 0)
        {
            _explosivePanel.Children.Add(Ui.Sub("Добавьте цели, чтобы увидеть расчёт."));
        }
        else
        {
            foreach (var e in RaidData.Explosives)
            {
                long total = TotalCount(e);
                var g = new Grid { Margin = new Thickness(0, 5, 0, 5) };
                for (int c = 0; c < widths.Length; c++) g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(widths[c]) });
                var name = Ui.Text(e.Name, 12.5, "Brush.Text");
                Grid.SetColumn(name, 0); g.Children.Add(name);
                var cnt = Ui.Mono(total.ToString("N0"), 13, "Brush.Accent", FontWeights.SemiBold);
                Grid.SetColumn(cnt, 1); g.Children.Add(cnt);
                string[] res = { Fmt(total * e.Sulfur), Fmt(total * e.Gunpowder), Fmt(total * e.Charcoal), Fmt(total * e.Cloth), Fmt(total * e.Metal), Fmt(total * e.Circuits) };
                for (int c = 0; c < res.Length; c++)
                {
                    var v = Ui.Mono(res[c], 12, "Brush.Muted");
                    v.Margin = new Thickness(4, 0, 0, 0);
                    Grid.SetColumn(v, c + 2);
                    g.Children.Add(v);
                }
                _explosivePanel.Children.Add(g);
                _explosivePanel.Children.Add(Ui.Divider());
            }
        }

        UpdateSummary();
    }

    private long TotalCount(RaidData.Explosive e)
    {
        long total = 0;
        foreach (var it in _items)
        {
            int hp = RaidData.GetHp(it.target, it.mat);
            total += (long)RaidData.CountFor(e, hp) * it.qty;
        }
        return total;
    }

    private static string Fmt(double v)
    {
        if (v <= 0) return "0";
        return ((long)Math.Ceiling(v)).ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
    }

    private void UpdateSummary()
    {
        if (_resourcePanel == null || _resourceExplosive == null) return;
        _resourcePanel.Children.Clear();
        int idx = Math.Clamp(_resourceExplosive.SelectedIndex, 0, RaidData.Explosives.Count - 1);
        var e = RaidData.Explosives[idx];
        long count = TotalCount(e);

        var grid = new UniformGrid { Columns = 6 };
        var cells = new (string label, string value)[]
        {
            ("Сера", Fmt(count * e.Sulfur)),
            ("Порох", Fmt(count * e.Gunpowder)),
            ("Уголь", Fmt(count * e.Charcoal)),
            ("ТНК (ткань)", Fmt(count * e.Cloth)),
            ("Металл", Fmt(count * e.Metal)),
            ("Микросхемы", Fmt(count * e.Circuits))
        };
        foreach (var (label, value) in cells)
        {
            var cell = new StackPanel { Margin = new Thickness(0, 0, 10, 6) };
            var v = Ui.Mono(value, 18, "Brush.Text", FontWeights.SemiBold);
            cell.Children.Add(v);
            var l = Ui.Text(label, 11.5, "Brush.Muted");
            l.Margin = new Thickness(0, 2, 0, 0);
            cell.Children.Add(l);
            grid.Children.Add(cell);
        }
        _resourcePanel.Children.Add(grid);

        _statusText.Text = _items.Count == 0
            ? "Список целей пуст."
            : $"Для выбранного типа «{e.Name}» потребуется {count:N0} ед. — ресурсы посчитаны с округлением вверх.";
    }
}
