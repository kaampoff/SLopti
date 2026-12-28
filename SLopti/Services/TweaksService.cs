namespace SLopti.Services;

using Microsoft.Win32;
using SLopti.Core;

public enum TweakRisk
{
    Safe,
    Moderate,
    Danger
}

/// <summary>Системные и сетевые твики Windows с уровнями риска, описаниями, экспортом реестра в .reg и откатом.</summary>
public static class TweaksService
{
    public sealed class TweakInfo
    {
        public string Id = "";
        public string Category = "";
        public string Title = "";
        public TweakRisk Risk;
        public string WhatItDoes = "";
        public string Attention = "";
        public string RegistryChanges = "";
        public string AfterValue = "";
        public Func<string> CurrentValue = () => "";
        public bool RequiresAdmin;
        public Func<bool> IsApplied = () => false;
        public Func<(bool ok, string message)> Apply = () => (false, "Не реализовано");
        public string[] RegistryKeysToBackup = Array.Empty<string>();
    }

    public static readonly string[] Categories =
    {
        "Процессор и питание",
        "Видеокарта и инпут-лаг",
        "Оперативная память",
        "Службы и телеметрия",
        "Сеть",
        "Интерфейс Windows"
    };

    private const string CatCpu = "Процессор и питание";
    private const string CatGpu = "Видеокарта и инпут-лаг";
    private const string CatRam = "Оперативная память";
    private const string CatServices = "Службы и телеметрия";
    private const string CatNet = "Сеть";
    private const string CatUi = "Интерфейс Windows";

    private const string UltimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
    private const string HighPerfGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    private const string SubProcessor = "54533251-82be-4824-96c1-47b60b740d00";
    private const string CpMinCores = "0cc5b647-c1df-4637-891a-dec35c318583";
    private const string CpMaxCores = "bc5038f7-23e0-4960-96da-33abaf5935ec";
    private const string SubUsb = "2a737441-1930-4402-8d77-b2bebba308a3";
    private const string UsbSelectiveSuspend = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";
    private const string SubPcie = "501a4d13-42af-4429-9fd1-a8218c268e20";
    private const string PcieAspm = "ee12f906-d277-404b-b6da-e5fa1a576df5";

    public static List<TweakInfo> All()
    {
        var list = new List<TweakInfo>
        {
        // ==================== ПРОЦЕССОР И ПИТАНИЕ ====================
        new TweakInfo
        {
            Id = "powerplan",
            Category = CatCpu,
            Title = "Схема питания «Максимальная производительность»",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: переключает Windows на скрытую схему Ultimate Performance. Процессор не сбрасывает частоту в играх и фоновых задачах, FPS ровнее.",
            Attention = "Побочный эффект: чуть выше энергопотребление и нагрев в простое. Ноутбукам желательно работать от сети.",
            RegistryChanges = "powercfg -duplicatescheme " + UltimateGuid + "\npowercfg /setactive " + UltimateGuid,
            RequiresAdmin = true,
            IsApplied = () => HardwareService.GetActiveSchemeGuid() is HighPerfGuid or UltimateGuid,
            Apply = ApplyPowerPlan
        },
        new TweakInfo
        {
            Id = "ifeo",
            Category = CatCpu,
            Title = "Высокий приоритет CPU и диска для RustClient.exe",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: через Image File Execution Options задаёт процессу игры высокий приоритет процессора и ввода-вывода, чтобы фоновые задачи не забирали ресурсы.",
            Attention = "Побочный эффект: почти нет. Параметр применяется только к RustClient.exe и не влияет на другие программы.",
            RegistryChanges = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Image File Execution Options\\RustClient.exe\\PerfOptions\n  CpuPriorityClass = 3 (High), IoPriority = 3 (High), PagePriority = 5",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe\PerfOptions", "CpuPriorityClass") == 3,
            Apply = ApplyIfeo,
            RegistryKeysToBackup = new[] { @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe" }
        },
        new TweakInfo
        {
            Id = "prioritysep",
            Category = CatCpu,
            Title = "Win32PrioritySeparation = 26 (hex)",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: меняет квант времени планировщика Windows, чтобы активная игра получала больше процессорного времени, чем фоновые окна.",
            Attention = "Побочный эффект: минимальный. Затрагивает только распределение квантов между окнами.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\PriorityControl\n  Win32PrioritySeparation = 26 (0x1A, DWORD)",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation") == 0x1A,
            Apply = ApplyPrioritySep,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\PriorityControl" }
        },
        new TweakInfo
        {
            Id = "coreparking",
            Category = CatCpu,
            Title = "Отключение парковки ядер CPU (Core Parking = 100%)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: запрещает Windows усыплять часть ядер в простое. Все ядра остаются готовыми к работе, FPS стабильнее в динамичных сценах.",
            Attention = "Внимание: выше нагрев и энергопотребление в простое, ноутбуки быстрее разряжаются. Настройка применяется к активной схеме питания.",
            RegistryChanges = "powercfg /setacvalueindex scheme_current " + SubProcessor + " " + CpMinCores + " 100\npowercfg /setacvalueindex scheme_current " + SubProcessor + " " + CpMaxCores + " 100\npowercfg /setactive scheme_current\nHKLM\\SYSTEM\\CurrentControlSet\\Control\\Power\\PowerSettings\\" + SubProcessor + "\\" + CpMinCores + "\n  Attributes = 0 (показывает настройку в powercfg)",
            RequiresAdmin = true,
            IsApplied = () => GetPowerSettingValue(SubProcessor, CpMinCores) == 100,
            Apply = ApplyCoreParking,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes", @"HKLM\SYSTEM\CurrentControlSet\Control\Power\PowerSettings\" + SubProcessor + @"\" + CpMinCores }
        },
        new TweakInfo
        {
            Id = "spectre",
            Category = CatCpu,
            Title = "Отключение митигаций Spectre / Meltdown",
            Risk = TweakRisk.Danger,
            WhatItDoes = "Что делает: отключает программные защиты Windows от аппаратных уязвимостей процессора. Даёт заметный прирост FPS на старых Intel (например, i3-10100F).",
            Attention = "Внимание: снижает защиту системы от уязвимостей CPU (Spectre, Meltdown, MDS). Используйте только на домашнем игровом ПК и не открывайте подозрительные сайты. Нужна перезагрузка.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\n  FeatureSettingsOverride = 3 (DWORD)\n  FeatureSettingsOverrideMask = 3 (DWORD)\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverride") == 3
                             && ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverrideMask") == 3,
            Apply = ApplySpectre,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management" }
        },
        new TweakInfo
        {
            Id = "mmcss",
            Category = CatCpu,
            Title = "MMCSS: SystemResponsiveness = 0",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: убирает 20% резерв процессора, которые Windows держит для мультимедиа-задач. Игра и звук получают полный доступ к CPU.",
            Attention = "Внимание: при одновременном воспроизведении музыки или записи экрана звук может изредка «плавать».",
            RegistryChanges = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\n  SystemResponsiveness = 0 (DWORD)",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness") == 0,
            Apply = ApplyMmcss,
            RegistryKeysToBackup = new[] { @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile" }
        },

        // ==================== ВИДЕОКАРТА И ИНПУТ-ЛАГ ====================
        new TweakInfo
        {
            Id = "hags",
            Category = CatGpu,
            Title = "Аппаратное планирование GPU (HAGS, HwSchMode = 2)",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: включает аппаратное планирование GPU. Видеокарта сама управляет очередью команд, задержка ввода снижается.",
            Attention = "Побочный эффект: нужна перезагрузка. На очень старых драйверах возможны артефакты - тогда верните откатом реестра.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers\n  HwSchMode = 2 (DWORD)\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => HardwareService.GetHags(),
            Apply = ApplyHags,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\GraphicsDrivers" }
        },
        new TweakInfo
        {
            Id = "gamedvr",
            Category = CatGpu,
            Title = "Отключение Game Bar и Xbox Game DVR",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: отключает фоновую запись экрана и оверлей Xbox. Освобождает 200-400 МБ ОЗУ и убирает микрофризы при записи клипов.",
            Attention = "Внимание: перестанут работать запись клипов через Win+G и оверлей Xbox Game Bar.",
            RegistryChanges = "HKCU\\System\\GameConfigStore: GameDVR_Enabled = 0, GameDVR_FSEBehaviorMode = 2\nHKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR: AppCaptureEnabled = 0\nHKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR: AllowGameDVR = 0",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled") == 0,
            Apply = ApplyGameDvr,
            RegistryKeysToBackup = new[] { @"HKCU\System\GameConfigStore", @"HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR" }
        },
        new TweakInfo
        {
            Id = "fso",
            Category = CatGpu,
            Title = "Отключение Fullscreen Optimizations и High DPI Override для RustClient.exe",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: отключает оптимизации полноэкранного режима для игры. RustClient.exe работает как классическое полноэкранное приложение без лишней композиции DWM.",
            Attention = "Побочный эффект: Alt+Tab может переключаться чуть медленнее. В редких случаях нужен режим «Полный экран» в настройках Rust.",
            RegistryChanges = "HKCU\\Software\\Microsoft\\Windows NT\\CurrentVersion\\AppCompatFlags\\Layers\n  «<папка Rust>\\RustClient.exe» = ~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE",
            RequiresAdmin = false,
            IsApplied = () => IsFsoApplied(),
            Apply = ApplyFso,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers" }
        },
        new TweakInfo
        {
            Id = "mouseaccel",
            Category = CatGpu,
            Title = "Отключение акселерации мыши",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: обнуляет MouseSpeed, MouseThreshold1 и MouseThreshold2. Движение прицела становится линейным и предсказуемым.",
            Attention = "Побочный эффект: нет. При желании верните галочку «Повышение точности указателя» в параметрах мыши Windows.",
            RegistryChanges = "HKCU\\Control Panel\\Mouse\n  MouseSpeed = \"0\", MouseThreshold1 = \"0\", MouseThreshold2 = \"0\"",
            RequiresAdmin = false,
            IsApplied = () => ReadString(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed") == "0",
            Apply = ApplyMouseAccel,
            RegistryKeysToBackup = new[] { @"HKCU\Control Panel\Mouse" }
        },
        new TweakInfo
        {
            Id = "stickykeys",
            Category = CatGpu,
            Title = "Отключение залипания клавиш и фильтрации ввода",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: отключает залипание клавиш, фильтрацию ввода и звуковое подтверждение. Случайное пятикратное нажатие Shift больше не блокирует клавиатуру в бою.",
            Attention = "Побочный эффект: спецвозможности ввода при необходимости включаются вручную в разделе «Специальные возможности».",
            RegistryChanges = "HKCU\\Control Panel\\Accessibility\\StickyKeys: Flags = \"506\"\nHKCU\\Control Panel\\Accessibility\\ToggleKeys: Flags = \"58\"\nHKCU\\Control Panel\\Accessibility\\FilterKeys: Flags = \"122\"",
            RequiresAdmin = false,
            IsApplied = () => ReadString(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags") == "506",
            Apply = ApplyStickyKeys,
            RegistryKeysToBackup = new[] { @"HKCU\Control Panel\Accessibility" }
        },
        new TweakInfo
        {
            Id = "mpo",
            Category = CatGpu,
            Title = "Отключение MPO (Multi-Plane Overlay)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: отключает аппаратный многослойный оверлей DWM (OverlayTestMode = 5). Часто убирает микрофризы, мерцание и чёрный экран при Alt+Tab в Windows 11.",
            Attention = "Внимание: в редких случаях может влиять на аппаратное ускорение в браузере или видеоплеере. Нужна перезагрузка.",
            RegistryChanges = "HKLM\\SOFTWARE\\Microsoft\\Windows\\Dwm\n  OverlayTestMode = 5 (DWORD)\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode") == 5,
            Apply = ApplyMpo,
            RegistryKeysToBackup = new[] { @"HKLM\SOFTWARE\Microsoft\Windows\Dwm" }
        },
        new TweakInfo
        {
            Id = "timer",
            Category = CatGpu,
            Title = "Timer Resolution 0.5 мс (GlobalTimerResolutionRequests = 1)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: разрешает приложениям запрашивать системный таймер с разрешением 0.5 мс. Ввод, физика и анимации обрабатываются чаще.",
            Attention = "Внимание: чуть выше энергопотребление. Параметр работает в Windows 11 22H2 и новее, нужна перезагрузка.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\kernel\n  GlobalTimerResolutionRequests = 1 (DWORD)\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests") == 1,
            Apply = ApplyTimerResolution,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\kernel" }
        },
        new TweakInfo
        {
            Id = "usbsuspend",
            Category = CatGpu,
            Title = "Отключение выборочной приостановки USB-портов",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: запрещает Windows усыплять USB-устройства в простое. Мышь, клавиатура и гарнитура не дают микрозадержек после паузы.",
            Attention = "Внимание: USB-устройства потребляют чуть больше энергии в простое. Особенно полезно на ноутбуках, работающих от сети.",
            RegistryChanges = "powercfg /setacvalueindex scheme_current " + SubUsb + " " + UsbSelectiveSuspend + " 0\npowercfg /setactive scheme_current",
            RequiresAdmin = true,
            IsApplied = () => GetPowerSettingValue(SubUsb, UsbSelectiveSuspend) == 0,
            Apply = ApplyUsbSuspend,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes" }
        },
        new TweakInfo
        {
            Id = "pcie",
            Category = CatGpu,
            Title = "Отключение энергосбережения PCI Express (Link State Power Management = Off)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: запрещает видеокарте и NVMe-диску переходить в энергосберегающие состояния PCIe. Реже просадки FPS и задержки при обращении к диску.",
            Attention = "Внимание: выше энергопотребление и нагрев в простое, на ноутбуках быстрее садится батарея.",
            RegistryChanges = "powercfg /setacvalueindex scheme_current " + SubPcie + " " + PcieAspm + " 0\npowercfg /setactive scheme_current",
            RequiresAdmin = true,
            IsApplied = () => GetPowerSettingValue(SubPcie, PcieAspm) == 0,
            Apply = ApplyPcieAspm,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes" }
        },

        // ==================== ОПЕРАТИВНАЯ ПАМЯТЬ ====================
        new TweakInfo
        {
            Id = "memcompression",
            Category = CatRam,
            Title = "Отключение сжатия памяти Windows (Disable-MMAgent -mc)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: отключает сжатие страниц памяти. Меньше нагрузки на CPU во время игры, меньше микрофризов на 16 ГБ ОЗУ.",
            Attention = "Внимание: при 16 ГБ ОЗУ и меньше система раньше начнёт использовать файл подкачки на SSD. Нужна перезагрузка. Откат - кнопкой включения (Enable-MMAgent -mc), импорт .reg сжатие памяти не возвращает.",
            RegistryChanges = "PowerShell: Disable-MMAgent -mc (компонент MemoryCompression)\nНапрямую в реестре не хранится - откат через Enable-MMAgent -mc.",
            RequiresAdmin = true,
            IsApplied = () => IsMemoryCompressionDisabled(),
            Apply = ApplyMemCompression
        },
        new TweakInfo
        {
            Id = "diskindex",
            Category = CatRam,
            Title = "Отключение индексации дисков и SysMain (Superfetch)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: отключает службу индексации Windows Search и SysMain. Диск не дёргается фоновыми задачами во время игры.",
            Attention = "Внимание: поиск файлов в Проводнике и меню Пуск станет медленнее, часто используемые программы могут запускаться чуть дольше.",
            RegistryChanges = "sc config SysMain start= disabled; sc stop SysMain\nsc config WSearch start= disabled; sc stop WSearch\nHKLM\\SYSTEM\\CurrentControlSet\\Services\\SysMain\\Start = 4\nHKLM\\SYSTEM\\CurrentControlSet\\Services\\WSearch\\Start = 4",
            RequiresAdmin = true,
            IsApplied = () => IsServiceDisabled("SysMain") && IsServiceDisabled("WSearch"),
            Apply = () => DisableServices(new[] { "SysMain", "WSearch" }, "Индексация и SysMain отключены."),
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Services\SysMain", @"HKLM\SYSTEM\CurrentControlSet\Services\WSearch" }
        },
        new TweakInfo
        {
            Id = "largesyscache",
            Category = CatRam,
            Title = "Увеличенный системный кэш файлов (LargeSystemCache = 1)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: Windows активнее держит файловый кэш в оперативной памяти. На 16 ГБ ОЗУ и больше это ускоряет загрузку карты и ассетов.",
            Attention = "Внимание: полезно только при 16 ГБ ОЗУ и больше. На 8 ГБ может ухудшить ситуацию. Нужна перезагрузка.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Memory Management\n  LargeSystemCache = 1 (DWORD)\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "LargeSystemCache") == 1,
            Apply = ApplyLargeSystemCache,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management" }
        },

        // ==================== СЛУЖБЫ И ТЕЛЕМЕТРИЯ ====================
        new TweakInfo
        {
            Id = "telemetry",
            Category = CatServices,
            Title = "Отключение телеметрии Windows (DiagTrack, dmwappushservice)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: останавливает службы телеметрии и запрещает отправку диагностических данных. Меньше фоновой активности и обращений к диску.",
            Attention = "Внимание: перестанут работать раздел «Диагностика и отзывы» и отправка отчётов об ошибках.",
            RegistryChanges = "sc config DiagTrack start= disabled; sc stop DiagTrack\nsc config dmwappushservice start= disabled; sc stop dmwappushservice\nHKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\DataCollection: AllowTelemetry = 0, DoNotShowFeedbackNotifications = 1",
            RequiresAdmin = true,
            IsApplied = () => IsServiceDisabled("DiagTrack") && IsServiceDisabled("dmwappushservice"),
            Apply = ApplyTelemetry,
            RegistryKeysToBackup = new[]
            {
                @"HKLM\SYSTEM\CurrentControlSet\Services\DiagTrack",
                @"HKLM\SYSTEM\CurrentControlSet\Services\dmwappushservice",
                @"HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection"
            }
        },
        new TweakInfo
        {
            Id = "xbox",
            Category = CatServices,
            Title = "Отключение служб Xbox (XblAuthManager, XblGameSave, XboxNetApiSvc, XboxGipSvc)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: останавливает фоновые службы Xbox. Освобождает память и убирает лишние процессы.",
            Attention = "Внимание: перестанут работать вход в Xbox Live, облачные сохранения и геймпады через Xbox-аксессуары до отката.",
            RegistryChanges = "sc config XblAuthManager start= disabled; sc stop XblAuthManager\nsc config XblGameSave start= disabled; sc stop XblGameSave\nsc config XboxNetApiSvc start= disabled; sc stop XboxNetApiSvc\nsc config XboxGipSvc start= disabled; sc stop XboxGipSvc",
            RequiresAdmin = true,
            IsApplied = () => IsServiceDisabled("XblAuthManager") && IsServiceDisabled("XblGameSave") && IsServiceDisabled("XboxNetApiSvc") && IsServiceDisabled("XboxGipSvc"),
            Apply = () => DisableServices(new[] { "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "XboxGipSvc" }, "Службы Xbox отключены."),
            RegistryKeysToBackup = new[]
            {
                @"HKLM\SYSTEM\CurrentControlSet\Services\XblAuthManager",
                @"HKLM\SYSTEM\CurrentControlSet\Services\XblGameSave",
                @"HKLM\SYSTEM\CurrentControlSet\Services\XboxNetApiSvc",
                @"HKLM\SYSTEM\CurrentControlSet\Services\XboxGipSvc"
            }
        },
        new TweakInfo
        {
            Id = "printer",
            Category = CatServices,
            Title = "Отключение службы печати Spooler и Fax",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: останавливает службу печати и факса. Освобождает память и закрывает известный вектор атак.",
            Attention = "Внимание: перестанет работать печать на принтере (включая PDF-принтер) до включения службы обратно.",
            RegistryChanges = "sc config Spooler start= disabled; sc stop Spooler\nsc config Fax start= disabled; sc stop Fax",
            RequiresAdmin = true,
            IsApplied = () => IsServiceDisabled("Spooler"),
            Apply = () => DisableServices(new[] { "Spooler", "Fax" }, "Служба печати и Fax отключены."),
            RegistryKeysToBackup = new[]
            {
                @"HKLM\SYSTEM\CurrentControlSet\Services\Spooler",
                @"HKLM\SYSTEM\CurrentControlSet\Services\Fax"
            }
        },
        new TweakInfo
        {
            Id = "gamingservices",
            Category = CatServices,
            Title = "Игровой режим служб (одним нажатием)",
            Risk = TweakRisk.Danger,
            WhatItDoes = "Что делает: останавливает DiagTrack, dmwappushservice, XblAuthManager, XblGameSave, XboxNetApiSvc, Fax и Spooler. Освобождает память и убирает фоновые задачи.",
            Attention = "Внимание: отключит печать на принтере, телеметрию и функции приложения Xbox до нажатия кнопки отката реестра. Не используйте, если печатаете или играете через Xbox-геймпад.",
            RegistryChanges = "Службы получают Start = 4 (отключена) и останавливаются:\nDiagTrack, dmwappushservice, XblAuthManager, XblGameSave, XboxNetApiSvc, Fax, Spooler",
            RequiresAdmin = true,
            IsApplied = () => IsServiceDisabled("DiagTrack") && IsServiceDisabled("Spooler") && IsServiceDisabled("XblAuthManager") && IsServiceDisabled("Fax"),
            Apply = () => DisableServices(new[] { "DiagTrack", "dmwappushservice", "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "Fax", "Spooler" }, "Игровой режим служб включён."),
            RegistryKeysToBackup = new[]
            {
                @"HKLM\SYSTEM\CurrentControlSet\Services\DiagTrack",
                @"HKLM\SYSTEM\CurrentControlSet\Services\dmwappushservice",
                @"HKLM\SYSTEM\CurrentControlSet\Services\XblAuthManager",
                @"HKLM\SYSTEM\CurrentControlSet\Services\XblGameSave",
                @"HKLM\SYSTEM\CurrentControlSet\Services\XboxNetApiSvc",
                @"HKLM\SYSTEM\CurrentControlSet\Services\Fax",
                @"HKLM\SYSTEM\CurrentControlSet\Services\Spooler"
            }
        },

        // ==================== СЕТЬ ====================
        new TweakInfo
        {
            Id = "nagle",
            Category = CatNet,
            Title = "Отключение алгоритма Нейгла (TcpAckFrequency = 1, TCPNoDelay = 1)",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: пакеты игры отправляются сразу, без задержки на объединение. Снижается задержка ввода на серверах с высоким пингом.",
            Attention = "Побочный эффект: минимальный. Чуть выше служебный трафик. Нужна перезагрузка.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip\\Parameters\\Interfaces\\{каждый активный интерфейс}\n  TcpAckFrequency = 1, TCPNoDelay = 1, TcpDelAckTicks = 0 (DWORD)",
            RequiresAdmin = true,
            IsApplied = () => CheckNagleDisabled(),
            Apply = ApplyNagle,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces" }
        },
        new TweakInfo
        {
            Id = "dns",
            Category = CatNet,
            Title = "Очистка DNS-кэша (ipconfig /flushdns)",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: сбрасывает локальный кэш DNS. Помогает, если серверы не находятся или игра долго ищет матч.",
            Attention = "Побочный эффект: нет. Безопасно выполнять в любой момент.",
            RegistryChanges = "ipconfig /flushdns",
            RequiresAdmin = false,
            IsApplied = () => false,
            Apply = ApplyDnsReset
        },
        new TweakInfo
        {
            Id = "networkthrottling",
            Category = CatNet,
            Title = "Отключение Network Throttling Index (0xFFFFFFFF)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: Windows перестаёт искусственно ограничивать сетевой трафик при воспроизведении мультимедиа. Меньше рывков пинга при музыке и стримах.",
            Attention = "Внимание: при скачивании торрентов и стриминге нагрузка на CPU может быть чуть выше.",
            RegistryChanges = "HKLM\\SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\Multimedia\\SystemProfile\n  NetworkThrottlingIndex = 0xFFFFFFFF (DWORD)",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex") == -1,
            Apply = ApplyNetworkThrottling,
            RegistryKeysToBackup = new[] { @"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile" }
        },
        new TweakInfo
        {
            Id = "winsock",
            Category = CatNet,
            Title = "Сброс стека Winsock (netsh winsock reset)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: сбрасывает сетевой стек Windows к стандартному состоянию. Лечит ошибки подключения после VPN, антивирусов и сетевых фильтров.",
            Attention = "Внимание: нужна перезагрузка. Сторонние надстройки сети (VPN-клиенты, файрволы) придётся переустановить или настроить заново.",
            RegistryChanges = "netsh winsock reset\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => false,
            Apply = ApplyWinsock,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Services\Winsock", @"HKLM\SYSTEM\CurrentControlSet\Services\Winsock2" }
        },
        new TweakInfo
        {
            Id = "ipv6",
            Category = CatNet,
            Title = "Отключение IPv6 (DisabledComponents = 0xFF)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: отключает протокол IPv6. Иногда убирает задержки при подключении к серверам, если провайдер не поддерживает IPv6.",
            Attention = "Внимание: перестанут работать сайты и сервисы, доступные только по IPv6. Нужна перезагрузка.",
            RegistryChanges = "HKLM\\SYSTEM\\CurrentControlSet\\Services\\Tcpip6\\Parameters\n  DisabledComponents = 255 (0xFF, DWORD)\nТребуется перезагрузка Windows.",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents") == 255,
            Apply = ApplyIpv6,
            RegistryKeysToBackup = new[] { @"HKLM\SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters" }
        },
        new TweakInfo
        {
            Id = "qos",
            Category = CatNet,
            Title = "Освобождение резерва QoS (NonBestEffortLimit = 0)",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: планировщик пакетов перестаёт держать 20% канала в резерве под QoS. Канал доступен игре полностью.",
            Attention = "Внимание: эффект заметен в основном на нестабильном канале. На современных сетях прирост минимальный.",
            RegistryChanges = "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\Psched\n  NonBestEffortLimit = 0 (DWORD)",
            RequiresAdmin = true,
            IsApplied = () => ReadDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit") == 0,
            Apply = ApplyQos,
            RegistryKeysToBackup = new[] { @"HKLM\SOFTWARE\Policies\Microsoft\Windows\Psched" }
        },

        // ==================== ИНТЕРФЕЙС WINDOWS ====================
        new TweakInfo
        {
            Id = "visualfx",
            Category = CatUi,
            Title = "Визуальные эффекты Windows: «Обеспечить наилучшее быстродействие»",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: отключает тени, анимации и сглаживание шрифтов в интерфейсе Windows. Меньше нагрузки на GPU и CPU в фоне.",
            Attention = "Побочный эффект: интерфейс Windows становится строже и быстрее, некоторые анимации исчезают.",
            RegistryChanges = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects\n  VisualFXSetting = 2 (DWORD)",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting") == 2,
            Apply = ApplyVisualFx,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects" }
        },
        new TweakInfo
        {
            Id = "transparency",
            Category = CatUi,
            Title = "Отключение прозрачности, анимации окон и задержки меню",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: убирает прозрачность панели задач и меню, анимацию сворачивания окон и задержку раскрытия меню. Интерфейс отзывается мгновенно.",
            Attention = "Побочный эффект: пропадает эффект прозрачности; меню открываются без анимации.",
            RegistryChanges = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize: EnableTransparency = 0\nHKCU\\Control Panel\\Desktop: MenuShowDelay = \"0\", DragFullWindows = \"0\"",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency") == 0,
            Apply = ApplyTransparency,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", @"HKCU\Control Panel\Desktop" }
        },
        new TweakInfo
        {
            Id = "notifications",
            Category = CatUi,
            Title = "Отключение рекламных предложений и уведомлений Windows",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: убирает всплывающие подсказки, рекламные предложения и уведомления приложений. Меньше фоновых прерываний в игре.",
            Attention = "Побочный эффект: перестанут приходить уведомления приложений и подсказки Windows.",
            RegistryChanges = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager\n  SubscribedContent-338389Enabled = 0, SystemPaneSuggestionsEnabled = 0, SilentInstalledAppsEnabled = 0\nHKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\PushNotifications: ToastEnabled = 0",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled") == 0,
            Apply = ApplyNotifications,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", @"HKCU\Software\Microsoft\Windows\CurrentVersion\PushNotifications" }
        },
        new TweakInfo
        {
            Id = "backgroundapps",
            Category = CatUi,
            Title = "Отключение фоновых приложений UWP и фонового поиска",
            Risk = TweakRisk.Moderate,
            WhatItDoes = "Что делает: запрещает приложениям из Microsoft Store работать в фоне. Меньше процессов в памяти во время игры.",
            Attention = "Внимание: Почта, Календарь, Фото и другие приложения Store перестанут обновляться в фоне до включения обратно.",
            RegistryChanges = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications\n  GlobalUserDisabled = 1 (DWORD)\nHKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Search: BackgroundAppGlobalToggle = 0 (DWORD)",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled") == 1,
            Apply = ApplyBackgroundApps,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Search" }
        },
        new TweakInfo
        {
            Id = "bingsearch",
            Category = CatUi,
            Title = "Отключение веб-поиска Bing в меню Пуск",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: поиск Windows работает только по локальным файлам и приложениям, без запросов в интернет.",
            Attention = "Побочный эффект: в меню Пуск не будет результатов поиска из интернета.",
            RegistryChanges = "HKCU\\Software\\Policies\\Microsoft\\Windows\\Explorer\n  DisableSearchBoxSuggestions = 1 (DWORD)",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions") == 1,
            Apply = ApplyBingSearch,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Policies\Microsoft\Windows\Explorer" }
        },
        new TweakInfo
        {
            Id = "autoplay",
            Category = CatUi,
            Title = "Отключение автозапуска и автовоспроизведения (AutoPlay)",
            Risk = TweakRisk.Safe,
            WhatItDoes = "Что делает: подключённые флешки и диски больше не открывают окна и не запускают приложения поверх игры.",
            Attention = "Побочный эффект: меню автозапуска не появится при подключении устройств.",
            RegistryChanges = "HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\AutoplayHandlers\n  DisableAutoplay = 1 (DWORD)",
            RequiresAdmin = false,
            IsApplied = () => ReadDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay") == 1,
            Apply = ApplyAutoPlay,
            RegistryKeysToBackup = new[] { @"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers" }
        }
        };
        foreach (var t in list) AttachPreview(t);
        return list;
    }

    // ==================== Превью «Сейчас -> После применения» ====================
    private static void AttachPreview(TweakInfo t)
    {
        const string Mm = @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management";
        const string SysProfile = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        switch (t.Id)
        {
            case "powerplan":
                t.AfterValue = "схема «Максимальная производительность»";
                t.CurrentValue = () => "схема «" + HardwareService.SchemeName(HardwareService.GetActiveSchemeGuid()) + "»";
                break;
            case "ifeo":
                t.AfterValue = "CpuPriorityClass = 3 (High), IoPriority = 3 (High), PagePriority = 5";
                t.CurrentValue = () => "CpuPriorityClass = " + DwordText(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe\PerfOptions", "CpuPriorityClass", "не задано");
                break;
            case "prioritysep":
                t.AfterValue = "Win32PrioritySeparation = 26 (0x1A)";
                t.CurrentValue = () => "Win32PrioritySeparation = " + DwordText(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", "не задано");
                break;
            case "coreparking":
                t.AfterValue = "Core Parking = 100% (все ядра активны)";
                t.CurrentValue = () => GetPowerSettingValue(SubProcessor, CpMinCores) is int v ? $"Core Parking = {v}%" : "Core Parking = не задано (по умолчанию)";
                break;
            case "spectre":
                t.AfterValue = "Override = 3, OverrideMask = 3 (митигации отключены)";
                t.CurrentValue = () => $"Override = {DwordText(Registry.LocalMachine, Mm, "FeatureSettingsOverride", "0")}, Mask = {DwordText(Registry.LocalMachine, Mm, "FeatureSettingsOverrideMask", "0")}";
                break;
            case "mmcss":
                t.AfterValue = "SystemResponsiveness = 0";
                t.CurrentValue = () => "SystemResponsiveness = " + DwordText(Registry.LocalMachine, SysProfile, "SystemResponsiveness", "20 (по умолчанию)");
                break;
            case "hags":
                t.AfterValue = "HwSchMode = 2 (HAGS включён)";
                t.CurrentValue = () =>
                {
                    var v = ReadDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode");
                    return v is int i ? $"HwSchMode = {i} ({(i == 2 ? "включён" : "выключен")})" : "HwSchMode = не задано (выключен)";
                };
                break;
            case "gamedvr":
                t.AfterValue = "GameDVR_Enabled = 0, AppCaptureEnabled = 0, AllowGameDVR = 0";
                t.CurrentValue = () => "GameDVR_Enabled = " + DwordText(Registry.CurrentUser, @"System\GameConfigStore", "GameDVR_Enabled", "не задано (включено)");
                break;
            case "fso":
                t.AfterValue = "RustClient.exe: ~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE";
                t.CurrentValue = () => IsFsoApplied() ? "RustClient.exe: оптимизации отключены" : "RustClient.exe: не задано (включены)";
                break;
            case "mouseaccel":
                t.AfterValue = "MouseSpeed = 0, MouseThreshold1 = 0, MouseThreshold2 = 0";
                t.CurrentValue = () => "MouseSpeed = " + StrText(Registry.CurrentUser, @"Control Panel\Mouse", "MouseSpeed", "не задано") + ", Threshold1 = " + StrText(Registry.CurrentUser, @"Control Panel\Mouse", "MouseThreshold1", "не задано");
                break;
            case "stickykeys":
                t.AfterValue = "StickyKeys = 506, ToggleKeys = 58, FilterKeys = 122";
                t.CurrentValue = () => "StickyKeys Flags = " + StrText(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "не задано");
                break;
            case "mpo":
                t.AfterValue = "OverlayTestMode = 5 (MPO отключён)";
                t.CurrentValue = () => "OverlayTestMode = " + DwordText(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", "не задано (MPO включён)");
                break;
            case "timer":
                t.AfterValue = "GlobalTimerResolutionRequests = 1 (таймер 0.5 мс)";
                t.CurrentValue = () => "GlobalTimerResolutionRequests = " + DwordText(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", "0");
                break;
            case "usbsuspend":
                t.AfterValue = "Выборочная приостановка USB = выключено";
                t.CurrentValue = () => "Выборочная приостановка USB: " + PowerOnOffText(SubUsb, UsbSelectiveSuspend);
                break;
            case "pcie":
                t.AfterValue = "Link State Power Management = выключено (Off)";
                t.CurrentValue = () => "Link State Power Management: " + PowerOnOffText(SubPcie, PcieAspm);
                break;
            case "memcompression":
                t.AfterValue = "сжатие памяти отключено";
                t.CurrentValue = () => "сжатие памяти: " + (IsMemoryCompressionDisabled() ? "отключено" : "включено");
                break;
            case "diskindex":
                t.AfterValue = "SysMain = отключена, WSearch = отключена";
                t.CurrentValue = () => $"SysMain: {ServiceStartText("SysMain")}, WSearch: {ServiceStartText("WSearch")}";
                break;
            case "largesyscache":
                t.AfterValue = "LargeSystemCache = 1";
                t.CurrentValue = () => "LargeSystemCache = " + DwordText(Registry.LocalMachine, Mm, "LargeSystemCache", "0 (по умолчанию)");
                break;
            case "telemetry":
                t.AfterValue = "DiagTrack = отключена, dmwappushservice = отключена, AllowTelemetry = 0";
                t.CurrentValue = () => $"DiagTrack: {ServiceStartText("DiagTrack")}, dmwappushservice: {ServiceStartText("dmwappushservice")}";
                break;
            case "xbox":
                t.AfterValue = "XblAuthManager, XblGameSave, XboxNetApiSvc, XboxGipSvc = отключены";
                t.CurrentValue = () => $"XblAuthManager: {ServiceStartText("XblAuthManager")}, XboxGipSvc: {ServiceStartText("XboxGipSvc")}";
                break;
            case "printer":
                t.AfterValue = "Spooler = отключена, Fax = отключена";
                t.CurrentValue = () => $"Spooler: {ServiceStartText("Spooler")}, Fax: {ServiceStartText("Fax")}";
                break;
            case "gamingservices":
                t.AfterValue = "7 служб отключены: DiagTrack, dmwappushservice, Xbox-службы, Fax, Spooler";
                t.CurrentValue = () => $"DiagTrack: {ServiceStartText("DiagTrack")}, Spooler: {ServiceStartText("Spooler")}";
                break;
            case "nagle":
                t.AfterValue = "TcpAckFrequency = 1, TCPNoDelay = 1, TcpDelAckTicks = 0 на всех активных интерфейсах";
                t.CurrentValue = () => CheckNagleDisabled() ? "Нейгл отключён (TcpAckFrequency = 1, TCPNoDelay = 1)" : "Нейгл включён (значения по умолчанию)";
                break;
            case "dns":
                t.AfterValue = "DNS-кэш очищен";
                t.CurrentValue = () => "разовое действие (не настройка)";
                break;
            case "networkthrottling":
                t.AfterValue = "NetworkThrottlingIndex = 0xFFFFFFFF (без ограничений)";
                t.CurrentValue = () => "NetworkThrottlingIndex = " + DwordText(Registry.LocalMachine, SysProfile, "NetworkThrottlingIndex", "10 (по умолчанию)");
                break;
            case "winsock":
                t.AfterValue = "стек Winsock сброшен (нужна перезагрузка)";
                t.CurrentValue = () => "разовое действие (не настройка)";
                break;
            case "ipv6":
                t.AfterValue = "DisabledComponents = 255 (0xFF, IPv6 отключён)";
                t.CurrentValue = () => "DisabledComponents = " + DwordText(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", "0 (IPv6 включён)");
                break;
            case "qos":
                t.AfterValue = "NonBestEffortLimit = 0 (резерв 0%)";
                t.CurrentValue = () => "NonBestEffortLimit = " + DwordText(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit", "не задано (резерв 20%)");
                break;
            case "visualfx":
                t.AfterValue = "VisualFXSetting = 2 (наилучшее быстродействие)";
                t.CurrentValue = () => "VisualFXSetting = " + DwordText(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", "0 (по выбору Windows)");
                break;
            case "transparency":
                t.AfterValue = "EnableTransparency = 0, MenuShowDelay = 0, DragFullWindows = 0";
                t.CurrentValue = () => "EnableTransparency = " + DwordText(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", "1 (включено)");
                break;
            case "notifications":
                t.AfterValue = "ToastEnabled = 0, рекламные предложения отключены";
                t.CurrentValue = () => "ToastEnabled = " + DwordText(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", "1 (включено)");
                break;
            case "backgroundapps":
                t.AfterValue = "GlobalUserDisabled = 1, BackgroundAppGlobalToggle = 0";
                t.CurrentValue = () => "GlobalUserDisabled = " + DwordText(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", "0 (включено)");
                break;
            case "bingsearch":
                t.AfterValue = "DisableSearchBoxSuggestions = 1";
                t.CurrentValue = () => "DisableSearchBoxSuggestions = " + DwordText(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", "не задано (Bing включён)");
                break;
            case "autoplay":
                t.AfterValue = "DisableAutoplay = 1";
                t.CurrentValue = () => "DisableAutoplay = " + DwordText(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay", "0 (включён)");
                break;
        }
    }

    private static string DwordText(RegistryKey root, string path, string name, string absent)
    {
        var v = ReadDword(root, path, name);
        return v.HasValue ? v.Value.ToString() : absent;
    }

    private static string StrText(RegistryKey root, string path, string name, string absent)
    {
        var v = ReadString(root, path, name);
        return string.IsNullOrEmpty(v) ? absent : v;
    }

    private static string ServiceStartText(string name)
    {
        var v = ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\{name}", "Start");
        return v switch
        {
            null => "нет службы",
            2 => "автозапуск",
            3 => "вручную",
            4 => "отключена",
            _ => "Start = " + v.Value
        };
    }

    private static string PowerOnOffText(string subGroup, string setting)
    {
        var v = GetPowerSettingValue(subGroup, setting);
        if (v == null) return "не задано (по умолчанию)";
        return v.Value == 0 ? "выключено" : "включено";
    }

    // ==================== Чтение реестра ====================
    public static int? ReadDword(RegistryKey root, string path, string name)
    {
        try
        {
            using var k = root.OpenSubKey(path);
            var v = k?.GetValue(name);
            if (v is int i) return i;
            return null;
        }
        catch { return null; }
    }

    public static string ReadString(RegistryKey root, string path, string name)
    {
        try
        {
            using var k = root.OpenSubKey(path);
            return k?.GetValue(name) as string;
        }
        catch { return null; }
    }

    private static bool SetDword(RegistryKey root, string path, string name, int value)
    {
        try
        {
            using var k = root.CreateSubKey(path);
            if (k == null) return false;
            k.SetValue(name, value, RegistryValueKind.DWord);
            return true;
        }
        catch { return false; }
    }

    private static bool SetString(RegistryKey root, string path, string name, string value)
    {
        try
        {
            using var k = root.CreateSubKey(path);
            if (k == null) return false;
            k.SetValue(name, value, RegistryValueKind.String);
            return true;
        }
        catch { return false; }
    }

    private static (bool, string) NoAdmin() => (false, "Нужны права администратора: перезапустите SLopti от имени администратора.");

    // ==================== Процессор и питание ====================
    private static (bool, string) ApplyPowerPlan()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        var (code, _, _) = ProcessRunner.Run("powercfg", $"/setactive {UltimateGuid}", 10000);
        if (code != 0)
        {
            ProcessRunner.Run("powercfg", $"-duplicatescheme {UltimateGuid}", 10000);
            (code, _, _) = ProcessRunner.Run("powercfg", $"/setactive {UltimateGuid}", 10000);
        }
        if (code != 0)
            (code, _, _) = ProcessRunner.Run("powercfg", $"/setactive {HighPerfGuid}", 10000);
        return code == 0 ? (true, "Схема питания переключена на «Максимальная производительность».") : (false, "Не удалось переключить схему питания.");
    }

    private static (bool, string) ApplyIfeo()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        try
        {
            using var k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\RustClient.exe\PerfOptions");
            k?.SetValue("CpuPriorityClass", 3, RegistryValueKind.DWord);
            k?.SetValue("IoPriority", 3, RegistryValueKind.DWord);
            k?.SetValue("PagePriority", 5, RegistryValueKind.DWord);
            return (true, "Приоритет для RustClient.exe установлен (CPU: High, I/O: High).");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyPrioritySep()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 0x1A)
            ? (true, "Win32PrioritySeparation установлен в 26 (hex 0x1A).")
            : (false, "Не удалось записать Win32PrioritySeparation.");
    }

    private static int? GetPowerSettingValue(string subGroup, string setting)
    {
        try
        {
            var scheme = HardwareService.GetActiveSchemeGuid();
            if (string.IsNullOrEmpty(scheme)) return null;
            return ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes\{scheme}\{subGroup}\{setting}", "ACSettingIndex");
        }
        catch { return null; }
    }

    private static (bool, string) SetPowerSetting(string subGroup, string setting, int value, string okMessage)
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        var (code, _, _) = ProcessRunner.Run("powercfg", $"/setacvalueindex scheme_current {subGroup} {setting} {value}", 10000);
        if (code != 0) return (false, "powercfg не смог изменить настройку схемы питания.");
        ProcessRunner.Run("powercfg", "/setactive scheme_current", 10000);
        return (true, okMessage);
    }

    private static (bool, string) ApplyCoreParking()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        SetDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Control\Power\PowerSettings\{SubProcessor}\{CpMinCores}", "Attributes", 0);
        var (code, _, _) = ProcessRunner.Run("powercfg", $"/setacvalueindex scheme_current {SubProcessor} {CpMinCores} 100", 10000);
        ProcessRunner.Run("powercfg", $"/setacvalueindex scheme_current {SubProcessor} {CpMaxCores} 100", 10000);
        ProcessRunner.Run("powercfg", "/setactive scheme_current", 10000);
        return code == 0 ? (true, "Парковка ядер отключена (100% ядер активны в активной схеме питания).") : (false, "powercfg не смог изменить параметр парковки ядер.");
    }

    private static (bool, string) ApplySpectre()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        bool a = SetDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverride", 3);
        bool b = SetDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "FeatureSettingsOverrideMask", 3);
        return a && b ? (true, "Митигации Spectre/Meltdown отключены. Перезагрузите ПК для применения.")
                      : (false, "Не удалось записать параметры митигаций.");
    }

    private static (bool, string) ApplyMmcss()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0)
            ? (true, "SystemResponsiveness = 0. Windows больше не резервирует 20% CPU под мультимедиа.")
            : (false, "Не удалось записать SystemResponsiveness.");
    }

    // ==================== Видеокарта и инпут-лаг ====================
    private static (bool, string) ApplyHags()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return HardwareService.SetHags(true) ? (true, "HAGS включён (HwSchMode = 2). Перезагрузите ПК для применения.") : (false, "Не удалось записать HwSchMode.");
    }

    private static (bool, string) ApplyGameDvr()
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(@"System\GameConfigStore"))
            {
                k?.SetValue("GameDVR_Enabled", 0, RegistryValueKind.DWord);
                k?.SetValue("GameDVR_FSEBehaviorMode", 2, RegistryValueKind.DWord);
                k?.SetValue("GameDVR_HonorUserFSEBehaviorMode", 1, RegistryValueKind.DWord);
                k?.SetValue("GameDVR_DXGIHonorFSEWindowsCompatible", 1, RegistryValueKind.DWord);
            }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\GameDVR"))
                k?.SetValue("AppCaptureEnabled", 0, RegistryValueKind.DWord);
            try
            {
                using var p = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Policies\Microsoft\Windows\GameDVR");
                p?.SetValue("AllowGameDVR", 0, RegistryValueKind.DWord);
            }
            catch { }
            return (true, "Game Bar и Xbox Game DVR отключены.");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static string RustClientExePath()
    {
        var rust = SteamService.FindRustPath();
        if (string.IsNullOrEmpty(rust)) return null;
        var exe = Path.Combine(rust, "RustClient.exe");
        return File.Exists(exe) ? exe : null;
    }

    private static bool IsFsoApplied()
    {
        var exe = RustClientExePath();
        if (exe == null) return false;
        var v = ReadString(Registry.CurrentUser, @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exe);
        return v != null && v.Contains("DISABLEDXMAXIMIZEDWINDOWEDMODE", StringComparison.OrdinalIgnoreCase);
    }

    private static (bool, string) ApplyFso()
    {
        var exe = RustClientExePath();
        if (exe == null) return (false, "RustClient.exe не найден: проверьте установку Rust через Steam.");
        return SetString(Registry.CurrentUser, @"Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers", exe, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE HIGHDPIAWARE")
            ? (true, "Fullscreen Optimizations отключены для RustClient.exe.")
            : (false, "Не удалось записать параметр совместимости.");
    }

    private static (bool, string) ApplyMouseAccel()
    {
        try
        {
            using var k = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse", true);
            if (k == null) return (false, "Ключ мыши не найден.");
            k.SetValue("MouseSpeed", "0");
            k.SetValue("MouseThreshold1", "0");
            k.SetValue("MouseThreshold2", "0");
            return (true, "Акселерация мыши отключена (перезайдите в систему для полного применения).");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyStickyKeys()
    {
        bool a = SetString(Registry.CurrentUser, @"Control Panel\Accessibility\StickyKeys", "Flags", "506");
        bool b = SetString(Registry.CurrentUser, @"Control Panel\Accessibility\ToggleKeys", "Flags", "58");
        bool c = SetString(Registry.CurrentUser, @"Control Panel\Accessibility\FilterKeys", "Flags", "122");
        return a && b && c ? (true, "Залипание клавиш, фильтрация ввода и звуковое подтверждение отключены.")
                           : (false, "Не удалось записать параметры специальных возможностей.");
    }

    private static (bool, string) ApplyMpo()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\Dwm", "OverlayTestMode", 5)
            ? (true, "MPO отключён (OverlayTestMode = 5). Перезагрузите ПК для применения.")
            : (false, "Не удалось записать OverlayTestMode.");
    }

    private static (bool, string) ApplyTimerResolution()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1)
            ? (true, "GlobalTimerResolutionRequests = 1. Перезагрузите ПК: приложения смогут запрашивать таймер 0.5 мс.")
            : (false, "Не удалось записать GlobalTimerResolutionRequests.");
    }

    private static (bool, string) ApplyUsbSuspend() =>
        SetPowerSetting(SubUsb, UsbSelectiveSuspend, 0, "Выборочная приостановка USB-портов отключена.");

    private static (bool, string) ApplyPcieAspm() =>
        SetPowerSetting(SubPcie, PcieAspm, 0, "Энергосбережение PCI Express отключено (Link State Power Management = Off).");

    // ==================== Оперативная память ====================
    private static bool? _memCompressionCache;
    private static DateTime _memCompressionAt;

    private static bool IsMemoryCompressionDisabled()
    {
        if (_memCompressionCache.HasValue && (DateTime.Now - _memCompressionAt).TotalSeconds < 15)
            return _memCompressionCache.Value;
        bool result = false;
        try
        {
            var (code, output, _) = ProcessRunner.Run("powershell.exe", "-NoProfile -Command \"(Get-MMAgent).MemoryCompression\"", 15000);
            result = code == 0 && output.Trim().Equals("False", StringComparison.OrdinalIgnoreCase);
        }
        catch { result = false; }
        _memCompressionCache = result;
        _memCompressionAt = DateTime.Now;
        return result;
    }

    private static (bool, string) ApplyMemCompression()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        var (code, _, err) = ProcessRunner.Run("powershell.exe", "-NoProfile -Command \"Disable-MMAgent -mc\"", 20000);
        _memCompressionCache = code == 0 ? false : _memCompressionCache;
        _memCompressionAt = DateTime.Now;
        if (code == 0) return (true, "Сжатие памяти отключено (Disable-MMAgent -mc). Перезагрузите ПК для применения.");
        return (false, "Не удалось отключить сжатие памяти" + (string.IsNullOrWhiteSpace(err) ? "." : ": " + err.Trim()));
    }

    private static (bool, string) ApplyLargeSystemCache()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "LargeSystemCache", 1)
            ? (true, "LargeSystemCache = 1. Перезагрузите ПК для применения.")
            : (false, "Не удалось записать LargeSystemCache.");
    }

    // ==================== Службы ====================
    private static bool DisableService(string name)
    {
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{name}", true);
            if (k == null) return true; // службы нет в этой редакции Windows - отключать нечего
            k.SetValue("Start", 4, RegistryValueKind.DWord);
            ProcessRunner.Run("sc.exe", $"stop {name}", 8000);
            return true;
        }
        catch { return false; }
    }

    private static bool IsServiceDisabled(string name)
    {
        var v = ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\{name}", "Start");
        if (v == null) return true; // службы нет
        return v == 4;
    }

    private static (bool, string) DisableServices(string[] names, string okMessage)
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        int count = 0;
        var failed = new List<string>();
        foreach (var n in names)
        {
            if (DisableService(n)) count++;
            else failed.Add(n);
        }
        if (failed.Count == 0) return (true, okMessage);
        return (false, "Не удалось отключить службы: " + string.Join(", ", failed));
    }

    private static (bool, string) ApplyTelemetry()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        var (ok, msg) = DisableServices(new[] { "DiagTrack", "dmwappushservice" }, "");
        SetDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0);
        SetDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\DataCollection", "DoNotShowFeedbackNotifications", 1);
        return ok ? (true, "Телеметрия Windows отключена (службы остановлены, AllowTelemetry = 0).") : (false, msg);
    }

    // ==================== Сеть ====================
    private static List<string> GetInterfaceGuids()
    {
        var result = new List<string>();
        try
        {
            using var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces");
            if (k == null) return result;
            result.AddRange(k.GetSubKeyNames());
        }
        catch { }
        return result;
    }

    private static bool CheckNagleDisabled()
    {
        try
        {
            bool any = false;
            foreach (var guid in GetInterfaceGuids())
            {
                using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}");
                if (k == null) continue;
                if (k.GetValue("DhcpIPAddress") == null && k.GetValue("IPAddress") == null) continue;
                any = true;
                if (ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}", "TcpAckFrequency") != 1) return false;
                if (ReadDword(Registry.LocalMachine, $@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}", "TCPNoDelay") != 1) return false;
            }
            return any;
        }
        catch { return false; }
    }

    private static (bool, string) ApplyNagle()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        try
        {
            int count = 0;
            foreach (var guid in GetInterfaceGuids())
            {
                try
                {
                    using var k = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\{guid}", true);
                    if (k == null) continue;
                    if (k.GetValue("DhcpIPAddress") == null && k.GetValue("IPAddress") == null) continue;
                    k.SetValue("TcpAckFrequency", 1, RegistryValueKind.DWord);
                    k.SetValue("TCPNoDelay", 1, RegistryValueKind.DWord);
                    k.SetValue("TcpDelAckTicks", 0, RegistryValueKind.DWord);
                    count++;
                }
                catch { }
            }
            return count > 0 ? (true, $"Алгоритм Нейгла отключён для {count} интерфейс(ов). Перезагрузите ПК.")
                             : (false, "Активные сетевые интерфейсы не найдены.");
        }
        catch (Exception ex) { return (false, "Ошибка: " + ex.Message); }
    }

    private static (bool, string) ApplyDnsReset()
    {
        var (code, _, _) = ProcessRunner.RunCmd("ipconfig /flushdns", 15000);
        return code == 0 ? (true, "DNS-кэш очищен (ipconfig /flushdns).") : (false, "Не удалось очистить DNS-кэш.");
    }

    private static (bool, string) ApplyNetworkThrottling()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", -1)
            ? (true, "NetworkThrottlingIndex = 0xFFFFFFFF. Ограничение сетевого трафика отключено.")
            : (false, "Не удалось записать NetworkThrottlingIndex.");
    }

    private static (bool, string) ApplyWinsock()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        var (code, _, err) = ProcessRunner.Run("netsh", "winsock reset", 20000);
        return code == 0 ? (true, "Стек Winsock сброшен. Перезагрузите ПК.")
                         : (false, "netsh winsock reset не выполнен" + (string.IsNullOrWhiteSpace(err) ? "." : ": " + err.Trim()));
    }

    private static (bool, string) ApplyIpv6()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters", "DisabledComponents", 255)
            ? (true, "IPv6 отключён (DisabledComponents = 0xFF). Перезагрузите ПК.")
            : (false, "Не удалось записать DisabledComponents.");
    }

    private static (bool, string) ApplyQos()
    {
        if (!AdminHelper.IsAdmin) return NoAdmin();
        return SetDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows\Psched", "NonBestEffortLimit", 0)
            ? (true, "Резерв QoS освобождён (NonBestEffortLimit = 0).")
            : (false, "Не удалось записать NonBestEffortLimit.");
    }

    // ==================== Интерфейс Windows ====================
    private static (bool, string) ApplyVisualFx()
    {
        return SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2)
            ? (true, "Визуальные эффекты переключены на «Обеспечить наилучшее быстродействие».")
            : (false, "Не удалось записать VisualFXSetting.");
    }

    private static (bool, string) ApplyTransparency()
    {
        bool a = SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0);
        bool b = SetString(Registry.CurrentUser, @"Control Panel\Desktop", "MenuShowDelay", "0");
        bool c = SetString(Registry.CurrentUser, @"Control Panel\Desktop", "DragFullWindows", "0");
        return a && b && c ? (true, "Прозрачность, анимация окон и задержка меню отключены.")
                           : (false, "Не удалось записать часть параметров интерфейса.");
    }

    private static (bool, string) ApplyNotifications()
    {
        SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0);
        SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0);
        SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0);
        bool ok = SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\PushNotifications", "ToastEnabled", 0);
        return ok ? (true, "Рекламные предложения и уведомления Windows отключены.") : (false, "Не удалось записать параметры уведомлений.");
    }

    private static (bool, string) ApplyBackgroundApps()
    {
        bool a = SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1);
        bool b = SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Search", "BackgroundAppGlobalToggle", 0);
        return a && b ? (true, "Фоновые приложения UWP и фоновый поиск отключены.") : (false, "Не удалось записать параметры фоновых приложений.");
    }

    private static (bool, string) ApplyBingSearch()
    {
        return SetDword(Registry.CurrentUser, @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1)
            ? (true, "Веб-поиск Bing в меню Пуск отключён.")
            : (false, "Не удалось записать DisableSearchBoxSuggestions.");
    }

    private static (bool, string) ApplyAutoPlay()
    {
        return SetDword(Registry.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers", "DisableAutoplay", 1)
            ? (true, "Автозапуск и автовоспроизведение отключены.")
            : (false, "Не удалось записать DisableAutoplay.");
    }

    // ==================== Экспорт и откат реестра ====================
    public static string BackupRegistryKeys(TweakInfo tweak)
    {
        if (tweak.RegistryKeysToBackup == null || tweak.RegistryKeysToBackup.Length == 0) return null;
        try
        {
            var dir = Path.Combine(SettingsStore.BackupsDir, "Registry", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "_" + tweak.Id);
            Directory.CreateDirectory(dir);
            var exported = new List<string>();
            foreach (var key in tweak.RegistryKeysToBackup)
            {
                var safeName = key.Replace("\\", "_").Replace(":", "") + ".reg";
                var file = Path.Combine(dir, safeName);
                var (code, _, _) = ProcessRunner.Run("reg.exe", $"export \"{key}\" \"{file}\" /y", 15000);
                if (code == 0 && File.Exists(file)) exported.Add(key);
            }
            File.WriteAllLines(Path.Combine(dir, "keys.txt"), exported);
            return dir;
        }
        catch { return null; }
    }

    public static string GetLatestRegistryBackupDir()
    {
        try
        {
            var root = Path.Combine(SettingsStore.BackupsDir, "Registry");
            if (!Directory.Exists(root)) return null;
            return Directory.GetDirectories(root).OrderByDescending(d => d).FirstOrDefault();
        }
        catch { return null; }
    }

    public static (bool ok, string message) RestoreLatestRegistryBackup()
    {
        var dir = GetLatestRegistryBackupDir();
        if (dir == null) return (false, "Резервных копий реестра нет.");
        int restored = 0, failed = 0;
        foreach (var file in Directory.GetFiles(dir, "*.reg"))
        {
            var (code, _, _) = ProcessRunner.Run("reg.exe", $"import \"{file}\"", 15000);
            if (code == 0) restored++; else failed++;
        }
        return (failed == 0 && restored > 0, $"Восстановлено веток реестра: {restored}" + (failed > 0 ? $", ошибок: {failed} (возможно, нужны права администратора)" : ""));
    }
}
