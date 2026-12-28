# SLopti

**SLopti** - безопасный оптимизатор для Rust (Windows 10/11 x64, C# .NET 8, WPF), сфокусированный на FPS, прицеле, растяге экрана, конфигах, кодах камер и системных твиках.
Для расчёта рейдов и генов в боковом меню есть мгновенный переход в проверенные веб-инструменты **RustExplore** и **Rust Breeder**, а обновления приложение получает само через GitHub Releases.
SLopti не читает и не изменяет память `RustClient.exe`, не внедряется в игру, не трогает файлы `RustClient_Data`, `Bundles` и `EasyAntiCheat` и не содержит макросов стрельбы.

- **Репозиторий:** https://github.com/kaampoff/SLopti
- **Скачать установщик:** https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe
- **Промо-сайт (GitHub Pages):** https://kaampoff.github.io/SLopti/
- **Автор и издатель:** kaampoff
- **Лицензия:** MIT

---

## Возможности (8 модулей)

| # | Модуль | Что делает |
|---|--------|-----------|
| 1 | **Диагностика системы** | WMI-сканер: CPU (ядра/потоки), GPU (VRAM, проверка подключения монитора к дискретной карте), ОЗУ (слоты, реальная частота, предупреждение при 2133 МГц без XMP), SSD/HDD для Windows, Rust и файла подкачки (`Win32_PageFileUsage`; тип накопителя определяется через IOCTL `StorageDeviceSeekPenaltyProperty`, работает без прав администратора; если тип не определён - статус «внимание», а не ложное «критично»), схема питания (`powercfg`), HAGS, аудит параметров запуска Rust в `localconfig.vdf` на вредные флаги. Кнопка «Автоисправить под моё железо». |
| 2 | **Конфигуратор Rust** | Полный комбайн по `client.cfg`: **50+ параметров** на подвкладках «Пресеты», «Потоки и память», «Графика и LOD», «Освещение и эффекты», «Звук, сеть и камера», «Весь client.cfg». У каждого параметра - понятное описание влияния на FPS и картинку. Настройка FOV и отдаления рук (`graphics.fov`, `graphics.vm_fov_scale`, `graphics.vm_horizontal_flip`), камеры (`client.headlerp`, `headlerp_inertia`, `input.holdtime`), встроенной компенсации возврата прицела (`player.recoilcomp`), детализации и LOD (`graphics.quality`, `terrain.quality`, `grass.quality`, `decor.quality`, `particle.quality`, `object.quality`, `building.quality`, `tree.quality`, `mesh.quality`, `graphics.lodbias`), дальности и теней (`graphics.drawdistance`, `graphics.shadowdistance`, `graphics.shadowmode`, `graphics.shadowcascades`, `graphics.shadowlights`, `graphics.grassshadows`, `graphics.contactshadows`), воды и постобработки (`water.quality`, `water.reflections`, `effects.aa`, `effects.maxgibs`, `graphics.dof`, `graphics.bloom`, `graphics.shafts`, `graphics.vignette`, `graphics.ssao`, `graphics.motionblur`, `graphics.chromaticaberration`, `graphics.lensdirt`, `graphics.branding`), памяти, сети и звука (`gc.buffer`, `gc.interval`, `global.maxthreads`, `physics.steps`, `net.limit`, `client.tickrate`, `audio.speakers`, `audio.voices`, `voice.loopback`, `voice.volume`, `audio.music_volume`). Встроенный **raw-редактор всего client.cfg** с поиском по ключу. Три пресета в один клик, автобэкап и откат. |
| 3 | **PvP-бинды и фишки (keys.cfg)** | Отдельный конструктор легальных консольных биндов: клик по полю клавиши - и нажимаете нужную кнопку на клавиатуре или мыши. В комплекте: комбат-зум FOV 90 -> 70, приближение и отдаление рук (`graphics.vm_fov_scale`), автобег с автоспринтом, автоатака и автофарм (`attack;duck`), умный автохил из выбранного слота, супер-прыжок (`+jump;+duck`), быстрый лут (`+hoverloot`), суицид (`kill`, выключен по умолчанию), выключение музыки и голосового чата, а также поле для своего бинда. Старые бинды игрока на другие клавиши сохраняются, перед записью создаётся бэкап. |
| 4 | **Растяг экрана (Stretched Res)** | Смена разрешения средствами WinAPI (`EnumDisplaySettings` / `ChangeDisplaySettingsEx`) без изменения файлов игры. Пресеты 1440×1080, 1280×1024, 1280×960, 1680×1050, 1080×1080 и своё разрешение (Ширина × Высота × Гц) с валидацией поддерживаемых режимов. Возврат нативного разрешения кнопкой, по `Ctrl+Alt+F7` и автоматически при закрытии `RustClient.exe`. |
| 5 | **Прицел (Crosshair X Style)** | Конструктор click-through оверлея: крест, Т-образный крест, точка, круг, шеврон, комбо «круг + крест». Длина, толщина, зазор, скругление, центральная точка, чёрная обводка, прозрачность, смещение X/Y. Превью с фонами (яркое небо, снег, ночной лес, стена МВК), неограниченные пресеты, экспорт/импорт в строку-код `SLX1;…`, глобальная клавиша `F8`. |
| 6 | **Коды камер (CCTV Station)** | Справочник кодов камер для Computer Station: большая/малая нефтевышки, космодром, аэропорт, город бандитов, мирный город, купол, паромный терминал. Поиск, фильтр по локации, копирование в один клик, динамические шаблоны подводных лабораторий и ракетной шахты, раздел «Мои камеры». |
| 7 | **Система и Сеть** | **34 твика** в 6 категориях (Процессор и питание, Видеокарта и инпут-лаг, Оперативная память, Службы и телеметрия, Сеть, Интерфейс Windows). У каждого твика - бейдж уровня риска (**Безопасно** / **Умеренно** / **Опасно**), строки «Что делает» и «Побочный эффект / Внимание», а также наглядный пример **«Сейчас -> После применения»**: текущее значение параметра читается из реестра/служб/схемы питания и сравнивается с целевым (например, `Win32PrioritySeparation = 0` -> `26 (0x1A)`). Есть фильтр по уровню риска и кнопка «Применить только безопасные твики (Рекомендуется)». Перед включением опасного твика открывается окно подтверждения с описанием изменений в реестре и кнопками «Я понимаю риск, применить (создастся бэкап)» / «Отмена». Встроенный **очиститель кэша ОЗУ (Standby List)** через `NtSetSystemInformation`: текущая загрузка памяти, кнопка «Очистить кэш ОЗУ сейчас» и автоочистка в фоне при занятой памяти более 80%. Авто-экспорт веток реестра в `.reg` и откат одной кнопкой. |
| 8 | **Очистка и Параметры запуска Steam** | Генератор строки запуска под железо: `-high -cpuCount=N -exThreads=M -gc.buffer B -nolog` (gc.buffer: 1024 для ≤8 ГБ, 2048 для 16 ГБ, 4096 для ≥32 ГБ), пояснение флагов, копирование, безопасная запись в `localconfig.vdf` с проверкой, что Steam закрыт, и бэкапом `localconfig.vdf.backup`. Очистка кэша шейдеров DirectX, NVIDIA/AMD, `%temp%` и логов/крашей Rust с подсчётом освобождённых МБ. |

### Веб-инструменты (RustExplore и Rust Breeder)

Встроенных калькуляторов рейда и генетики в приложении нет: SLopti сфокусирован на FPS, прицеле, растяге экрана, конфигах, кодах камер и системных твиках. В боковом меню, в отдельном компактном блоке **«Веб-инструменты»** над переключателем тем, есть две кнопки с иконкой внешней ссылки:

- **Калькулятор рейда** - открывает в браузере пользователя `https://rustexplore.com` (в статус-баре: `Открыт калькулятор рейда RustExplore в браузере`).
- **Калькулятор генетики** - открывает в браузере пользователя `https://rustbreeder.com/` (в статус-баре: `Открыт калькулятор скрещивания Rust Breeder в браузере`).

Оба перехода выполняются через `Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })` и не требуют интернета внутри самого приложения.

### Горячие клавиши и экран запуска

- **Экран запуска:** при старте SLopti появляется окно с анимацией логотипа (щит рисуется контуром, молния проявляется, полоса загрузки заполняется), после чего главное окно плавно появляется (прозрачность 0→1 и масштаб 0.93→1.0 за 380 мс). У `SLopti.exe` и `SLopti-Setup.exe` есть встроенная фирменная иконка (`Resources\SLopti.ico`, 16-256 px), она же используется в окне и на панели задач.
- **Изменяемые глобальные горячие клавиши:** по умолчанию `F8` включает/выключает оверлей прицела, а `Ctrl+Alt+F7` мгновенно возвращает нативное разрешение. Обе комбинации можно переназначить: кнопка «Изменить» на вкладках «Прицел» и «Растяг экрана» - нажмите новую комбинацию (модификатор + клавиша или F1-F12). Комбинация сохраняется в `settings.json`, проверяется на конфликт с другой функцией и занятость другой программой (через `RegisterHotKey`).

### Что входит в 34 твика «Системы и Сети»

- **Процессор и питание:** схема «Максимальная производительность» (Безопасно), приоритет CPU/IO для `RustClient.exe` (Безопасно), `Win32PrioritySeparation = 26 (hex)` (Безопасно), отключение парковки ядер CPU (Умеренно), `MMCSS: SystemResponsiveness = 0` (Умеренно), отключение митигаций Spectre/Meltdown (Опасно).
- **Видеокарта и инпут-лаг:** HAGS (Безопасно), отключение Game Bar / Xbox DVR (Безопасно), отключение Fullscreen Optimizations и High DPI Override для `RustClient.exe` (Безопасно), отключение акселерации мыши (Безопасно), отключение залипания клавиш и фильтрации ввода (Безопасно), отключение MPO (Умеренно), Timer Resolution 0.5 мс (Умеренно), отключение выборочной приостановки USB (Умеренно), отключение энергосбережения PCI Express (Умеренно).
- **Оперативная память:** отключение сжатия памяти `Disable-MMAgent -mc` (Умеренно), отключение индексации дисков и `SysMain` (Умеренно), `LargeSystemCache = 1` (Умеренно).
- **Службы и телеметрия:** отключение телеметрии (Умеренно), служб Xbox (Умеренно), службы печати и Fax (Умеренно), «Игровой режим служб» одним нажатием (Опасно).
- **Сеть:** отключение алгоритма Нейгла (Безопасно), очистка DNS-кэша (Безопасно), отключение Network Throttling Index (Умеренно), сброс Winsock (Умеренно), отключение IPv6 (Умеренно), освобождение резерва QoS (Умеренно).
- **Интерфейс Windows:** визуальные эффекты «наилучшее быстродействие» (Безопасно), отключение прозрачности и анимации окон (Безопасно), отключение уведомлений и рекламных предложений (Безопасно), отключение фоновых приложений UWP (Умеренно), отключение веб-поиска Bing в Пуске (Безопасно), отключение AutoPlay (Безопасно).

## Автообновление через GitHub Releases

- **Единый источник версии:** версия задаётся в `<Version>` в `SLopti\SLopti.csproj` и `SLopti.Setup\SLopti.Setup.csproj` (по умолчанию `1.0.0`), а `build.ps1` принимает параметр `-Version` и передаёт его в оба проекта. В коде версия читается через `Assembly.GetExecutingAssembly().GetName().Version` (`Core\AppInfo.cs`, `SetupInfo.cs`) и отображается в шапке и статус-баре приложения (`v1.0.0`).
- **Фоновая проверка:** через 2 секунды после запуска `Services\UpdateService.cs` запрашивает `https://api.github.com/repos/kaampoff/SLopti/releases/latest` (`HttpClient`, `User-Agent: SLopti-Updater`, таймаут 8 секунд), парсит JSON через `System.Text.Json` и сравнивает `tag_name` (без префикса `v`) с текущей версией через `System.Version`.
- **Плашка обновления:** если на GitHub версия новее, в верхней части окна плавно появляется плашка «Доступна новая версия SLopti vX.X.X», краткий список изменений из `body` релиза и кнопки «Обновить сейчас» и «Позже». Если версия актуальна или нет интернета, фоновая проверка проходит тихо; при ручном нажатии кнопки «Обновления» в шапке статус-бар пишет `У вас установлена актуальная версия` или `Не удалось проверить обновления`.
- **Установка в один клик:** «Обновить сейчас» находит в `assets` релиза файл `SLopti-Setup.exe` (запасной URL - `https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe`), скачивает его в `%TEMP%\SLopti-Setup-Update.exe` с прогрессом в процентах и мегабайтах, проверяет, что файл существует и его размер больше 1 МБ, запускает `SLopti-Setup-Update.exe --update` и закрывает приложение.
- **Тихий режим установщика:** `SLopti-Setup.exe --update` (или `--silent`) ждёт завершения процесса `SLopti.exe`, молча распаковывает новый `SLopti.exe` в папку установки (из `InstallDir` в `settings.json`, из пути запущенного процесса или `%LocalAppData%\SLopti`), сохраняя `settings.json`, пресеты прицела и бэкапы, обновляет запись в реестре и автоматически запускает обновлённый `SLopti.exe`.

## Уровни риска твиков

- **БЕЗОПАСНО** (зелёный бейдж, `#10B981`) - не влияет на стабильность Windows и безопасность данных, можно включать всем: схема питания, отключение Game Bar, очистка кэша, `gc.buffer`.
- **УМЕРЕННО** (янтарный бейдж, `#F59E0B`) - меняет поведение системы или отключает второстепенные функции: например, служба печати перестанет работать до возврата, а сжатие памяти лучше не выключать при 8 ГБ ОЗУ. Может потребоваться перезагрузка.
- **ОПАСНО / ДЛЯ ПРОДВИНУТЫХ** (красный бейдж, `#EF4444`) - глубокие системные правки с серьёзными побочными эффектами: отключение митигаций Spectre/Meltdown снижает аппаратную защиту процессора от уязвимостей; «Игровой режим служб» отключает печать, телеметрию и функции Xbox. Перед применением открывается окно подтверждения: что именно изменится в реестре, чем это рискованно, кнопки «Я понимаю риск, применить (создастся бэкап)» и «Отмена».

## Дизайн-система

- Тема по умолчанию - **Obsidian Rust**: фон `#09090B`, панели `#111114`, ховер `#18181C`, микро-границы `1px solid #222226`, скругления `6px` (карточки) и `4px` (кнопки), акцент `#D95338`, холодный белый `#F4F4F5`.
- Шрифты: `Segoe UI Variable Text, Golos Text, Segoe UI`; моноширинный - `Cascadia Code, IBM Plex Mono, Consolas` с табличными цифрами.
- Векторные иконки (Stroke 1.5px) вместо эмодзи.
- **12 тёмных тем** с переключением в реальном времени (подмена `ResourceDictionary` без перезапуска): Obsidian Rust, Pure OLED, Carbon Emerald, Midnight Cobalt, Stealth Amber, Monochrome Slate, Crimson Tactical, Arctic Cyan, Royal Violet, Sulfur Lime, Copper Sand, Deep Graphite.
- Нативные WPF-анимации: экран запуска (анимация отрисовки логотипа и полосы загрузки), запуск главного окна (Opacity 0→1 за 380 мс + масштаб 0.93→1.0 с `CubicEase EaseOut`), перетекание индикатора вкладок (200 мс `QuinticEase`), переход контента (Opacity + сдвиг по Y на 8px), плавные тумблеры, плавное появление плашки обновления.

## Безопасность и EAC

SLopti **не делает** следующего:

1. Не читает, не пишет и не инжектит код в память `RustClient.exe` - никаких `ReadProcessMemory`, `WriteProcessMemory`, DLL-инжектов, хуков DirectX.
2. Не изменяет и не удаляет файлы `RustClient_Data`, `Bundles`, `EasyAntiCheat` и игровые ассеты.
3. Не создаёт макросы отдачи (no-recoil) и не автоматизирует стрельбу или движение. PvP-бинды - это обычные консольные команды Rust, которые игрок и так может ввести в консоль вручную.
4. Оверлей прицела - отдельное прозрачное окно Windows (`Topmost`, `WS_EX_TRANSPARENT` + `WS_EX_LAYERED`, click-through), не взаимодействующее с окном и процессом игры.

Изменяются только пользовательские файлы настроек: `client.cfg`, `keys.cfg` (папка `cfg` Rust) и `localconfig.vdf` Steam - всегда с резервной копией и откатом. Системные твики меняют только настройки Windows и перед каждым изменением экспортируют затронутые ветки реестра в `.reg`.

> SLopti не является официальным продуктом Facepunch Studios или Steam. Rust - товарный знак Facepunch Studios LTD.

## Установка

1. Скачайте [SLopti-Setup.exe](https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe).
2. Запустите установщик, выберите папку (по умолчанию `%LocalAppData%\SLopti`), тему по умолчанию, ярлык на рабочем столе и запуск после установки.
3. Установщик распакует `SLopti.exe`, создаст ярлык и зарегистрирует программу в «Параметры → Приложения» Windows (издатель `kaampoff`).
4. Удаление: «Параметры → Приложения → SLopti → Удалить» или `SLopti.exe --uninstall`.
5. Тихий режим для автообновления: `SLopti-Setup.exe --update` (или `--silent`) - ждёт закрытия `SLopti.exe`, заменяет его и запускает обновлённый.

Для твиков, затрагивающих `HKLM` (схема питания, HAGS, приоритет `RustClient.exe`, `Win32PrioritySeparation`, алгоритм Нейгла, службы, очистка Standby List и другие), нужны права администратора - запустите SLopti от имени администратора или нажмите «Перезапустить от имени администратора» на вкладке «Система и Сеть». Твики `HKCU` (мышь, интерфейс, уведомления, Game Bar) применяются без прав администратора.

## Сборка из исходников

Требования: Windows 10/11 x64, [.NET 8 SDK](https://download.microsoft.com) - точнее, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`dotnet --list-sdks` должен показать `8.0.x`).

```powershell
# из корня репозитория, версия по умолчанию 1.0.0
powershell -ExecutionPolicy Bypass -File .\build.ps1

# или с явной версией (передаётся в оба проекта как Version/AssemblyVersion/FileVersion)
powershell -ExecutionPolicy Bypass -File .\build.ps1 -Version 1.0.0
```

Скрипт `build.ps1` выполняет:

1. `dotnet publish` проекта `SLopti` в self-contained single-file (`SLopti.exe`) с версией из параметра `-Version`.
2. Встраивание `SLopti.exe` как `EmbeddedResource` в `SLopti.Setup`.
3. Публикацию `SLopti.Setup` в self-contained single-file с той же версией.
4. Копирование готовых файлов в `dist\`: `SLopti.exe` и `SLopti-Setup.exe`.

Быстрая сборка только основного приложения:

```powershell
dotnet build .\SLopti\SLopti.csproj -c Release
```

## Структура репозитория

```
SLopti.sln
build.ps1                  # сборка SLopti.exe → установщик → dist\SLopti-Setup.exe (параметр -Version)
SLopti\                    # основное WPF-приложение
  App.xaml(.cs)            # запуск, --uninstall, инициализация тем
  MainWindow.xaml(.cs)     # кастомная рамка, 8 вкладок, блок «Веб-инструменты», плашка обновления,
                           # статус-бар, хоткеи F8 / Ctrl+Alt+F7, захват клавиш для биндов
  Styles.xaml              # стили кнопок, полей, скроллбаров, тумблеров и т.д.
  Themes\                  # 12 тем (ResourceDictionary)
  Core\                    # ThemeManager, SettingsStore, BackupService, NativeMethods, Ui, CrosshairSettings,
                           # KeyNameMapper, ToggleSwitch, IconFactory, AppInfo, Uninstaller и др.
  Services\                # HardwareService (WMI), SteamService, RustConfigService/IO, RustCvarCatalog (50 параметров),
                           # PvpBindsData (каталог биндов), DisplayService, LaunchOptionsService, TweaksService (34 твика),
                           # MemoryCleaner (Standby List), CleanupService, CctvData, QuickSpecs, UpdateService (автообновление)
  Pages\                   # DiagnosticsPage, RustConfigPage, PvpBindsPage, StretchedResPage, CrosshairPage,
                           # CctvPage, SystemTweaksPage, CleanupSteamPage
SLopti.Setup\              # кастомный WPF-установщик (560×380) с вшитым SLopti.exe
                           # SetupInfo.cs (версия из сборки), SilentUpdater.cs (режим --update / --silent)
docs\                      # промо-сайт для GitHub Pages (index.html, styles.css, app.js)
dist\                      # результат сборки (SLopti.exe, SLopti-Setup.exe) - не коммитится
```

## Технологии

- C# 12 / .NET 8 (`net8.0-windows`), WPF, `WindowChrome`
- `System.Management` (WMI), `Microsoft.Win32.Registry`, WinAPI P/Invoke (`user32`, `kernel32`, `advapi32`, `ntdll`), `powercfg`, `netsh`, `sc.exe`, `reg.exe`, PowerShell для `Disable-MMAgent`
- `HttpClient` + `System.Text.Json` для автообновления через GitHub Releases API
- `System.Text.Json` для настроек (`%LocalAppData%\SLopti\settings.json`)
- Промо-сайт: чистый HTML5 + CSS3 + Vanilla JS, шрифты Golos Text и IBM Plex Mono (Google Fonts)

## Лицензия

MIT © kaampoff. См. [LICENSE](LICENSE).
