namespace SLopti.Pages;

using System.Windows;
using System.Windows.Controls;
using SLopti.Core;
using SLopti.Services;

/// <summary>Вкладка 1: Диагностика системы (Hardware &amp; Bottleneck Scanner).</summary>
public class DiagnosticsPage : PageBase
{
    private readonly StackPanel _rows = new();
    private readonly TextBlock _scanInfo;
    private readonly TextBlock _summary;
    private HardwareService.Report _report;
    private bool _scanning;

    public DiagnosticsPage(MainWindow host) : base(host)
    {
        AddHeader("Диагностика системы", "Hardware & Bottleneck Scanner: процессор, видеокарта, память, накопители, схема питания, HAGS и параметры запуска Rust.");

        var rescanBtn = Ui.Btn("Сканировать заново", (_, _) => Rescan(), "Btn.Secondary", "refresh");
        var fixBtn = Ui.Btn("Автоисправить под моё железо", (_, _) => AutoFix(), "Btn.Primary", "wrench");
        _scanInfo = Ui.Text("", 12, "Brush.Muted", mono: false);
        var toolbar = Ui.HStack(10, rescanBtn, fixBtn, _scanInfo);
        _scanInfo.Margin = new Thickness(10, 0, 0, 0);
        Add(toolbar, bottom: 14);

        // Таблица
        var tableStack = new StackPanel();
        var header = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        AddCell(header, 0, Ui.Text("СТАТУС", 10.5, "Brush.Dim", FontWeights.SemiBold));
        AddCell(header, 1, Ui.Text("КОМПОНЕНТ", 10.5, "Brush.Dim", FontWeights.SemiBold));
        AddCell(header, 2, Ui.Text("ДАННЫЕ", 10.5, "Brush.Dim", FontWeights.SemiBold));
        tableStack.Children.Add(header);
        tableStack.Children.Add(Ui.Divider());
        tableStack.Children.Add(_rows);
        Add(Ui.Card(tableStack, 16), bottom: 14);

        // Итог
        _summary = Ui.Sub("Нажмите «Сканировать заново» для повторной проверки.");
        Add(Ui.Section("Итог", null, _summary));
    }

    private static void AddCell(Grid g, int col, UIElement el)
    {
        if (col > 0 && el is FrameworkElement fe) fe.Margin = new Thickness(8, 0, 0, 0);
        Grid.SetColumn(el, col);
        g.Children.Add(el);
    }

    public override void OnActivated()
    {
        if (_report == null && !_scanning) Rescan();
    }

    private async void Rescan()
    {
        if (_scanning) return;
        _scanning = true;
        _scanInfo.Text = "Сканирование…";
        Host.SetStatus("Диагностика: сканирование системы…");
        try
        {
            var rep = await Task.Run(() => HardwareService.Scan());
            _report = rep;
            Render(rep);
            _scanInfo.Text = "Обновлено: " + DateTime.Now.ToString("HH:mm:ss");
            Host.SetStatus("Диагностика завершена.");
        }
        catch (Exception ex)
        {
            _scanInfo.Text = "Ошибка сканирования: " + ex.Message;
        }
        finally
        {
            _scanning = false;
        }
    }

    private void Render(HardwareService.Report r)
    {
        _rows.Children.Clear();
        int ok = 0, warn = 0, crit = 0;

        void Row(StatusKind kind, string component, string details)
        {
            switch (kind)
            {
                case StatusKind.Ok: ok++; break;
                case StatusKind.Warn: warn++; break;
                case StatusKind.Critical: crit++; break;
            }
            var g = new Grid { Margin = new Thickness(0, 8, 0, 8) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var badge = Ui.StatusBadge(kind);
            badge.HorizontalAlignment = HorizontalAlignment.Left;
            badge.VerticalAlignment = VerticalAlignment.Top;
            AddCell(g, 0, badge);
            var comp = Ui.Text(component, 12.5, "Brush.Text", FontWeights.SemiBold);
            comp.VerticalAlignment = VerticalAlignment.Top;
            AddCell(g, 1, comp);
            var det = Ui.Text(details, 12, "Brush.Muted", wrap: true);
            AddCell(g, 2, det);
            _rows.Children.Add(g);
            var sep = new Border { Height = 1 };
            sep.SetResourceReference(Border.BackgroundProperty, "Brush.Border");
            _rows.Children.Add(sep);
        }

        // 1. CPU
        {
            var cpu = r.CpuName;
            var kind = StatusKind.Ok;
            if (r.CpuCores <= 2) kind = StatusKind.Critical;
            else if (r.CpuCores <= 4 || cpu.Contains("Celeron", StringComparison.OrdinalIgnoreCase) || cpu.Contains("Pentium", StringComparison.OrdinalIgnoreCase) || cpu.Contains("Athlon", StringComparison.OrdinalIgnoreCase))
                kind = StatusKind.Warn;
            string extra = kind == StatusKind.Critical ? "\nПроцессор слабый для Rust - ориентируйтесь на пресет «Максимальный FPS»." :
                           kind == StatusKind.Warn ? "\n4 ядра - минимум для комфортной игры; используйте пресет «Слабый CPU / Средний GPU»." : "";
            Row(kind, "Процессор", $"{cpu}\n{r.CpuCores} физических ядер / {r.CpuThreads} логических потоков · макс. {r.CpuMaxMhz} МГц{extra}");
        }

        // 2. GPU
        {
            var sb = new System.Text.StringBuilder();
            foreach (var g in r.Gpus)
            {
                string vram = g.VramBytes > 0 ? FormatGb(g.VramBytes) + " VRAM" : "VRAM н/д";
                sb.AppendLine($"{g.Name} ({vram}, {(g.IsIntegrated ? "встроенная" : "дискретная")}){(g.IsActive ? " ← активна" : "")}");
            }
            if (r.Gpus.Count == 0) sb.AppendLine("Видеоадаптеры не обнаружены.");
            StatusKind kind;
            string advice = "";
            if (r.HasDiscrete && r.HasIntegrated && !r.ActiveIsDiscrete)
            {
                kind = StatusKind.Warn;
                advice = "\nМонитор подключён к встроенной графике! Подключите кабель к дискретной видеокарте или выберите её в панели NVIDIA/AMD.";
            }
            else if (!r.HasDiscrete)
            {
                kind = StatusKind.Warn;
                advice = "\nДискретная видеокарта не обнаружена - FPS в Rust будет низким.";
            }
            else if (r.HasDiscrete && r.ActiveIsDiscrete) kind = StatusKind.Ok;
            else kind = StatusKind.Info;
            Row(kind, "Видеокарта", sb.ToString().TrimEnd() + advice);
        }

        // 3. RAM
        {
            double gb = r.RamTotalBytes / 1024.0 / 1024.0 / 1024.0;
            string slots = r.RamSlotsTotal > 0 ? $"{r.RamSlotsUsed}/{r.RamSlotsTotal} слотов" : "слоты н/д";
            string speed = r.RamSpeedMhz > 0 ? $"{r.RamSpeedMhz} МГц" : "частота н/д";
            StatusKind kind = StatusKind.Ok;
            string advice = "";
            if (gb < 8) { kind = StatusKind.Critical; advice = "\nМеньше 8 ГБ ОЗУ - Rust будет сильно тормозить."; }
            else if (gb < 16) { kind = StatusKind.Warn; advice = "\n8-12 ГБ - желательно 16 ГБ и файл подкачки на SSD."; }
            else if (r.RamSpeedMhz > 0 && r.RamSpeedMhz <= 2133) { kind = StatusKind.Warn; advice = "\n2133 МГц - вероятно, выключен профиль XMP / EXPO в BIOS."; }
            Row(kind, "Оперативная память", $"{gb:0.#} ГБ · {slots} · реальная частота {speed}{advice}");
        }

        // 4. Диски
        {
            var sb = new System.Text.StringBuilder();
            foreach (var d in r.Disks)
            {
                string type = d.IsKnown ? (d.IsSsd ? "SSD" : "HDD") : "тип не определён";
                string model = string.IsNullOrWhiteSpace(d.Model) ? "" : " · " + d.Model;
                double gb = d.SizeBytes / 1024.0 / 1024.0 / 1024.0;
                sb.AppendLine($"{d.Letter} - {type}{model} ({gb:0.#} ГБ)");
            }
            if (r.Disks.Count == 0) sb.AppendLine("Накопители не определены.");

            static string DiskWord(string drive, bool known, bool ssd) => $"{drive} {(known ? (ssd ? "SSD" : "HDD") : "тип не определён")}";
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(r.WindowsDrive)) parts.Add("Windows на " + DiskWord(r.WindowsDrive, r.WindowsDiskKnown, r.WindowsOnSsd));
            if (!string.IsNullOrEmpty(r.PagefileDrive)) parts.Add("Файл подкачки на " + DiskWord(r.PagefileDrive, r.PagefileDiskKnown, r.PagefileOnSsd));
            if (!string.IsNullOrEmpty(r.RustDrive)) parts.Add("Rust на " + DiskWord(r.RustDrive, r.RustDiskKnown, r.RustOnSsd));
            sb.Append(string.Join(" · ", parts));

            StatusKind kind = StatusKind.Ok;
            string advice = "";
            if (r.WindowsDiskKnown)
            {
                if (!r.WindowsOnSsd) { kind = StatusKind.Critical; advice = "\nWindows установлен на HDD - это главный источник фризов."; }
                else if (!string.IsNullOrEmpty(r.RustDrive) && r.RustDiskKnown && !r.RustOnSsd) { kind = StatusKind.Warn; advice = "\nRust установлен на HDD - перенесите игру на SSD."; }
                else if (r.PagefileDiskKnown && !r.PagefileOnSsd) { kind = StatusKind.Warn; advice = "\nФайл подкачки на HDD - перенесите его на SSD."; }
            }
            else
            {
                kind = StatusKind.Warn;
                advice = "\nНе удалось определить тип системного накопителя (SSD/HDD). Это не ошибка системы - проверьте тип диска в «Диспетчере задач -> Производительность».";
            }
            Row(kind, "Накопители", sb.ToString() + advice);
        }

        // 5. Схема питания
        {
            StatusKind kind = r.PowerIsHighPerformance ? StatusKind.Ok :
                              r.PowerSchemeGuid == "a1841308-3541-4fab-bc81-f71556f20b4a" ? StatusKind.Critical : StatusKind.Warn;
            string advice = r.PowerIsHighPerformance ? "" : "\nВключите «Максимальную производительность» на вкладке «Система и Сеть».";
            Row(kind, "Схема питания", $"Активна: «{r.PowerSchemeName}»{advice}");
        }

        // 6. HAGS
        Row(r.HagsEnabled ? StatusKind.Ok : StatusKind.Warn, "HAGS",
            r.HagsEnabled ? "Аппаратное планирование GPU включено (HwSchMode = 2)." : "Выключено - включите на вкладке «Система и Сеть» (требуется перезагрузка).");

        // 7. Параметры запуска Rust
        {
            if (string.IsNullOrEmpty(r.LocalConfigPath))
            {
                Row(StatusKind.Info, "Запуск Rust", "localconfig.vdf Steam не найден - запустите Steam хотя бы раз.");
            }
            else if (r.LaunchOptionIssues.Count > 0)
            {
                Row(StatusKind.Warn, "Запуск Rust", $"Найдены проблемы в параметрах запуска: «{r.LaunchOptions}»\n- " + string.Join("\n- ", r.LaunchOptionIssues) + "\nНажмите «Автоисправить под моё железо».");
            }
            else
            {
                string opts = string.IsNullOrWhiteSpace(r.LaunchOptions) ? "не заданы" : $"«{r.LaunchOptions}»";
                Row(StatusKind.Ok, "Запуск Rust", $"Параметры запуска чистые: {opts}");
            }
        }

        // 8. Rust путь
        Row(string.IsNullOrEmpty(r.RustPath) ? StatusKind.Warn : StatusKind.Ok, "Папка Rust",
            string.IsNullOrEmpty(r.RustPath) ? "Папка Rust не найдена - проверьте установку Steam и Rust." : r.RustPath);

        _summary.Text = $"Проверено пунктов: {ok + warn + crit}. Норма - {ok}, внимание - {warn}, критично - {crit}." +
                        (crit > 0 ? " Устраните критические проблемы в первую очередь." : warn > 0 ? " Рекомендуется выполнить «Автоисправить под моё железо»." : " Система настроена оптимально.");
        _summary.SetResourceReference(TextBlock.ForegroundProperty, crit > 0 ? "Brush.Danger" : warn > 0 ? "Brush.Warn" : "Brush.Success");
    }

    private static string FormatGb(long bytes)
    {
        double gb = bytes / 1024.0 / 1024.0 / 1024.0;
        return gb >= 1 ? $"{gb:0.#} ГБ" : $"{bytes / 1024.0 / 1024.0:0} МБ";
    }

    private async void AutoFix()
    {
        if (_report == null) { Rescan(); return; }
        var r = _report;
        var notes = new List<string>();

        // 1. Параметры запуска Steam
        if (!string.IsNullOrEmpty(r.LocalConfigPath))
        {
            if (ProcessRunner.IsProcessRunning("steam"))
            {
                notes.Add("• Параметры запуска: Steam запущен - закройте Steam и повторите автоисправление.");
            }
            else
            {
                double ramGb = r.RamTotalBytes / 1024.0 / 1024.0 / 1024.0;
                var opt = LaunchOptionsService.Build(r.CpuCores, r.CpuThreads, ramGb, true, true);
                var (ok, msg) = LaunchOptionsService.WriteLaunchOptions(r.LocalConfigPath, opt);
                notes.Add(ok ? $"• Параметры запуска Steam обновлены: {opt}" : "• Параметры запуска: " + msg);
            }
        }

        // 2. client.cfg - сбалансированный пресет
        var rust = r.RustPath ?? SteamService.FindRustPath();
        if (!string.IsNullOrEmpty(rust))
        {
            double ramGb = r.RamTotalBytes / 1024.0 / 1024.0 / 1024.0;
            var preset = RustConfigService.GetPreset("balance", (int)Math.Round(ramGb), r.CpuThreads);
            var (ok, msg) = RustConfigIO.WriteClientCfg(rust, preset);
            notes.Add(ok ? "• client.cfg: применён пресет «Слабый CPU / Средний GPU (Баланс)»." : "• client.cfg: " + msg);
        }

        // 3. Схема питания
        if (!r.PowerIsHighPerformance)
        {
            if (AdminHelper.IsAdmin)
            {
                var pp = TweaksService.All().First(t => t.Id == "powerplan");
                var (ok, msg) = pp.Apply();
                notes.Add(ok ? "• Питание: " + msg : "• Питание: " + msg);
            }
            else notes.Add("• Питание: нужны права администратора (перезапустите SLopti от имени администратора).");
        }

        // 4. HAGS
        if (!r.HagsEnabled)
        {
            if (AdminHelper.IsAdmin)
            {
                var ok = HardwareService.SetHags(true);
                notes.Add(ok ? "• HAGS включён (нужна перезагрузка ПК)." : "• HAGS: не удалось изменить параметр.");
            }
            else notes.Add("• HAGS: нужны права администратора.");
        }

        if (notes.Count == 0) notes.Add("Всё уже настроено оптимально - изменений не требуется.");
        Host.ShowInfoDialog("Автоисправление под ваше железо", string.Join("\n", notes));
        Host.SetStatus("Автоисправление завершено.");
        await Task.Delay(300);
        Rescan();
    }
}
