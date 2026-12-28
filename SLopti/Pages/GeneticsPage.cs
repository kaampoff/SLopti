namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 7: Генетика и скрещивание (Crossbreeding) для фермеров Rust.</summary>
public class GeneticsPage : PageBase
{
    private readonly List<GeneticsEngine.Seedling> _seedlings = new();
    private readonly StackPanel _slotsPanel = new();
    private readonly ComboBox _goalCombo;
    private readonly TextBlock _goalDesc;
    private readonly StackPanel _resultPanel = new();
    private Button _addBtn;

    public GeneticsPage(MainWindow host) : base(host)
    {
        AddHeader("Генетика и скрещивание (Crossbreeding)", "Калькулятор выведения идеальных генов для конопли, ягод, картофеля и тыквы: GGGYYY, GGGGYY, GGGGGG.");

        // ---- Цель ----
        var goalBody = new StackPanel();
        _goalCombo = Ui.Combo(GeneticsEngine.Goals.Select(g => g.Name), 1, 420);
        _goalCombo.SelectionChanged += (_, _) => UpdateGoalDesc();
        goalBody.Children.Add(_goalCombo);
        _goalDesc = Ui.Sub("");
        _goalDesc.Margin = new Thickness(0, 8, 0, 0);
        goalBody.Children.Add(_goalDesc);

        var legend = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        legend.Children.Add(GeneChip('G', "рост"));
        legend.Children.Add(GeneChip('Y', "урожай"));
        legend.Children.Add(GeneChip('H', "выносливость"));
        legend.Children.Add(GeneChip('W', "красный ген"));
        legend.Children.Add(GeneChip('X', "красный ген"));
        var weights = Ui.Sub("  Вес генов при наследовании: зелёные G / Y / H — 0.6, красные W / X — 1.0.");
        weights.Margin = new Thickness(0, 0, 0, 6);
        weights.VerticalAlignment = VerticalAlignment.Center;
        legend.Children.Add(weights);
        goalBody.Children.Add(legend);
        Add(Ui.Section("Цель скрещивания", null, goalBody), bottom: 14);

        // ---- Саженцы ----
        var slotsBody = new StackPanel();
        slotsBody.Children.Add(Ui.Sub("Добавьте от 2 до 6 имеющихся саженцев. Клик по букве меняет ген по кругу: G → Y → H → W → X."));
        _slotsPanel.Margin = new Thickness(0, 8, 0, 8);
        slotsBody.Children.Add(_slotsPanel);

        _addBtn = Ui.Btn("Добавить саженец", (_, _) => AddSeedling(), "Btn.Secondary", "plus");
        _addBtn.HorizontalAlignment = HorizontalAlignment.Left;
        slotsBody.Children.Add(_addBtn);
        Add(Ui.Section("Мои саженцы (2–6 слотов)", null, slotsBody), bottom: 14);

        // ---- Кнопка расчёта ----
        var calcBtn = Ui.Btn("Подобрать схему грядки", (_, _) => Compute(), "Btn.Primary", "genetics");
        calcBtn.HorizontalAlignment = HorizontalAlignment.Left;
        calcBtn.Height = 36;
        Add(calcBtn, bottom: 14);

        // ---- Результаты ----
        Add(Ui.Section("Оптимальные схемы скрещивания", "Центральный саженец получает комбинацию генов родителей. Родители расставляются вокруг центра по схеме 3×3.", _resultPanel));

        // Стартовые саженцы
        _seedlings.Add(new GeneticsEngine.Seedling { Name = "Саженец 1", Genes = new[] { 'G', 'G', 'G', 'G', 'Y', 'Y' } });
        _seedlings.Add(new GeneticsEngine.Seedling { Name = "Саженец 2", Genes = new[] { 'G', 'Y', 'Y', 'Y', 'Y', 'Y' } });
        UpdateGoalDesc();
        RebuildSlots();
    }

    private static Border GeneChip(char gene, string tooltip)
    {
        bool green = GeneticsEngine.IsGreen(gene);
        var b = new Border
        {
            Width = 24,
            Height = 24,
            CornerRadius = new CornerRadius(4),
            Margin = new Thickness(0, 0, 4, 4),
            ToolTip = $"{gene} — {tooltip} (вес {GeneticsEngine.Weight(gene):0.0})",
            Child = Ui.Mono(gene.ToString(), 12.5, green ? "Brush.Success" : "Brush.Danger", FontWeights.SemiBold)
        };
        b.Child.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        b.Child.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        b.SetResourceReference(Border.BackgroundProperty, green ? "Brush.SuccessSoft" : "Brush.DangerSoft");
        b.SetResourceReference(Border.BorderBrushProperty, green ? "Brush.Success" : "Brush.Danger");
        b.BorderThickness = new Thickness(1);
        return b;
    }

    private static StackPanel GeneRow(string genes, double size = 12.5, bool bold = true)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var ch in genes)
        {
            var tb = Ui.Mono(ch.ToString(), size, GeneticsEngine.IsGreen(ch) ? "Brush.Success" : "Brush.Danger", bold ? FontWeights.SemiBold : FontWeights.Normal);
            tb.Margin = new Thickness(1, 0, 1, 0);
            sp.Children.Add(tb);
        }
        return sp;
    }

    private void UpdateGoalDesc()
    {
        var g = GeneticsEngine.Goals[Math.Clamp(_goalCombo.SelectedIndex, 0, GeneticsEngine.Goals.Length - 1)];
        _goalDesc.Text = $"{g.Name}. {g.Description}";
    }

    private void AddSeedling()
    {
        if (_seedlings.Count >= 6) { Host.SetStatus("Максимум 6 саженцев."); return; }
        _seedlings.Add(new GeneticsEngine.Seedling { Name = $"Саженец {_seedlings.Count + 1}", Genes = new[] { 'G', 'G', 'G', 'G', 'G', 'G' } });
        RebuildSlots();
    }

    private void RebuildSlots()
    {
        _slotsPanel.Children.Clear();
        for (int i = 0; i < _seedlings.Count; i++)
        {
            int idx = i;
            var s = _seedlings[i];
            var row = new Grid { Margin = new Thickness(0, 4, 0, 4) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(136) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var nameBox = Ui.Input(s.Name, "Имя саженца", 128);
            nameBox.TextChanged += (_, _) => s.Name = nameBox.Text;
            Grid.SetColumn(nameBox, 0);
            row.Children.Add(nameBox);

            var genes = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            for (int p = 0; p < 6; p++) genes.Children.Add(MakeGeneButton(idx, p));
            Grid.SetColumn(genes, 1);
            row.Children.Add(genes);

            var remove = Ui.IconBtn("trash", "Удалить саженец", null);
            remove.VerticalAlignment = VerticalAlignment.Center;
            remove.Margin = new Thickness(8, 0, 0, 0);
            remove.Click += (_, _) =>
            {
                if (_seedlings.Count <= 2) { Host.SetStatus("Для скрещивания нужно минимум 2 саженца."); return; }
                _seedlings.RemoveAt(idx);
                RebuildSlots();
            };
            Grid.SetColumn(remove, 3);
            row.Children.Add(remove);

            _slotsPanel.Children.Add(row);
        }
        if (_addBtn != null) _addBtn.IsEnabled = _seedlings.Count < 6;
        if (_seedlings.Count > 0) Compute();
    }

    private Button MakeGeneButton(int seedIdx, int pos)
    {
        char cur = _seedlings[seedIdx].Genes[pos];
        var tb = Ui.Mono(cur.ToString(), 13, GeneticsEngine.IsGreen(cur) ? "Brush.Success" : "Brush.Danger", FontWeights.SemiBold);
        var btn = new Button
        {
            Style = Ui.SysStyle("Btn.Base"),
            Width = 30,
            Height = 30,
            Padding = new Thickness(0),
            Margin = new Thickness(3, 0, 0, 0),
            Content = tb,
            ToolTip = "Сменить ген: G → Y → H → W → X"
        };
        btn.SetResourceReference(Control.BackgroundProperty, GeneticsEngine.IsGreen(cur) ? "Brush.SuccessSoft" : "Brush.DangerSoft");
        btn.SetResourceReference(Control.BorderBrushProperty, "Brush.Border");
        btn.Click += (_, _) =>
        {
            const string alphabet = "GYHWX";
            var c = _seedlings[seedIdx].Genes[pos];
            int ci = alphabet.IndexOf(c);
            char next = alphabet[(ci + 1) % alphabet.Length];
            _seedlings[seedIdx].Genes[pos] = next;
            tb.Text = next.ToString();
            bool green = GeneticsEngine.IsGreen(next);
            tb.SetResourceReference(TextBlock.ForegroundProperty, green ? "Brush.Success" : "Brush.Danger");
            btn.SetResourceReference(Control.BackgroundProperty, green ? "Brush.SuccessSoft" : "Brush.DangerSoft");
            Compute();
        };
        return btn;
    }

    private void Compute()
    {
        _resultPanel.Children.Clear();
        if (_seedlings.Count < 2)
        {
            _resultPanel.Children.Add(Ui.Sub("Добавьте минимум 2 саженца для расчёта."));
            return;
        }
        var goal = GeneticsEngine.Goals[Math.Clamp(_goalCombo.SelectedIndex, 0, GeneticsEngine.Goals.Length - 1)];
        var combos = GeneticsEngine.FindBest(_seedlings, goal.Pattern, 3);
        if (combos.Count == 0)
        {
            _resultPanel.Children.Add(Ui.Sub("Не удалось подобрать комбинацию."));
            return;
        }

        int rank = 1;
        foreach (var combo in combos)
        {
            if (rank > 1)
            {
                var spacer = new Border { Height = 1, Margin = new Thickness(0, 12, 0, 12) };
                spacer.SetResourceReference(Border.BackgroundProperty, "Brush.Border");
                _resultPanel.Children.Add(spacer);
            }
            _resultPanel.Children.Add(BuildComboCard(combo, rank++, goal.Pattern));
        }
    }

    private UIElement BuildComboCard(GeneticsEngine.Combo combo, int rank, string target)
    {
        var body = new StackPanel();

        // Заголовок варианта
        var head = new WrapPanel();
        var title = Ui.Text($"Вариант {rank}", 14, "Brush.Text", FontWeights.SemiBold);
        title.Margin = new Thickness(0, 0, 10, 4);
        head.Children.Add(title);
        var bMatch = Ui.Badge($"СОВПАДЕНИЕ {combo.MatchPercent:0}%", "Brush.Success", "Brush.SuccessSoft");
        bMatch.Margin = new Thickness(0, 0, 6, 4);
        head.Children.Add(bMatch);
        var bStab = Ui.Badge($"СТАБИЛЬНОСТЬ {combo.StabilityPercent:0}%", "Brush.Accent", "Brush.AccentSoft");
        bStab.Margin = new Thickness(0, 0, 6, 4);
        head.Children.Add(bStab);
        var bTarget = Ui.Badge($"ЦЕЛЬ {target}", "Brush.Muted", "Brush.Hover", mono: true);
        bTarget.Margin = new Thickness(0, 0, 6, 4);
        head.Children.Add(bTarget);
        body.Children.Add(head);

        // Схема грядки 3×3
        var grid = new Grid { Margin = new Thickness(0, 10, 0, 8), HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 0; i < 3; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(62) });
        }

        void PlaceCell(int row, int col, string caption, string genes, bool center = false)
        {
            var cell = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(3),
                Padding = new Thickness(4, 4, 4, 4)
            };
            cell.SetResourceReference(Border.BackgroundProperty, center ? "Brush.AccentSoft" : "Brush.Surface2");
            cell.SetResourceReference(Border.BorderBrushProperty, center ? "Brush.Accent" : "Brush.Border");
            var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var cap = Ui.Text(caption, 10.5, "Brush.Muted");
            cap.HorizontalAlignment = HorizontalAlignment.Center;
            cap.TextTrimming = TextTrimming.CharacterEllipsis;
            cap.MaxWidth = 114;
            sp.Children.Add(cap);
            var g = GeneRow(genes, center ? 14.5 : 12.5);
            g.Margin = new Thickness(0, 3, 0, 0);
            sp.Children.Add(g);
            cell.Child = sp;
            Grid.SetRow(cell, row);
            Grid.SetColumn(cell, col);
            grid.Children.Add(cell);
        }

        var p = combo.ParentIndices;
        if (p.Count > 0) PlaceCell(0, 1, _seedlings[p[0]].Name, _seedlings[p[0]].GeneString);
        if (p.Count > 1) PlaceCell(2, 1, _seedlings[p[1]].Name, _seedlings[p[1]].GeneString);
        if (p.Count > 2) PlaceCell(1, 0, _seedlings[p[2]].Name, _seedlings[p[2]].GeneString);
        if (p.Count > 3) PlaceCell(1, 2, _seedlings[p[3]].Name, _seedlings[p[3]].GeneString);
        PlaceCell(1, 1, "Потомок", combo.Predicted, center: true);
        body.Children.Add(grid);

        // Родители
        var parents = string.Join("  ·  ", p.Select(i => $"{_seedlings[i].Name} ({_seedlings[i].GeneString})"));
        var parentText = Ui.Sub("Родители: " + parents);
        parentText.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        body.Children.Add(parentText);
        var predText = Ui.Sub("Ожидаемый геном потомка: " + combo.Predicted + (combo.Predicted == target ? " — полное совпадение с целью!" : ""));
        predText.Margin = new Thickness(0, 3, 0, 0);
        body.Children.Add(predText);

        return body;
    }

    public override void OnActivated()
    {
        if (_resultPanel.Children.Count == 0) Compute();
    }
}
