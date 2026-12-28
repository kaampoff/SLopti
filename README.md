# SLopti

**SLopti** — безопасный оптимизатор и PvP/PvE-инструментарий для Rust (Windows 10/11 x64, C# .NET 8, WPF).  
Приложение не читает и не изменяет память `RustClient.exe`, не внедряется в игру, не трогает файлы `RustClient_Data`, `Bundles` и `EasyAntiCheat` и не содержит макросов стрельбы.

- **Репозиторий:** https://github.com/kaampoff/SLopti
- **Скачать установщик:** https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe
- **Промо-сайт (GitHub Pages):** https://kaampoff.github.io/SLopti/
- **Автор и издатель:** kaampoff
- **Лицензия:** MIT

---

## Возможности (9 модулей)

| # | Модуль | Что делает |
|---|--------|-----------|
| 1 | **Диагностика системы** | WMI-сканер: CPU (ядра/потоки), GPU (VRAM, проверка подключения монитора к дискретной карте), ОЗУ (слоты, реальная частота, предупреждение при 2133 МГц без XMP), SSD/HDD для Windows, Rust и файла подкачки (`Win32_PageFileUsage`), схема питания (`powercfg`), HAGS, аудит параметров запуска Rust в `localconfig.vdf` на вредные флаги. Кнопка «Автоисправить под моё железо». |
| 2 | **Конфигуратор Rust** | Автопоиск папки Rust через реестр Steam и `libraryfolders.vdf`. Безопасный построчный парсер `ключ "значение"` для `client.cfg` / `keys.cfg`, автобэкап и откат. Три пресета в один клик («Слабый CPU / Средний GPU», «Максимальный FPS (PvP)», «Чистая картинка без фризов») и тонкая настройка (`gc.buffer`, `gc.interval`, `global.maxthreads`, `effects.maxgibs`, `graphics.shadowdistance`, `water.quality`, `tree.quality`, `mesh.quality`, `physics.steps`). PvP-бинды сохраняют личные бинды пользователя. |
| 3 | **Растяг экрана (Stretched Res)** | Смена разрешения средствами WinAPI (`EnumDisplaySettings` / `ChangeDisplaySettingsEx`) без изменения файлов игры. Пресеты 1440×1080, 1280×1024, 1280×960, 1680×1050, 1080×1080 и своё разрешение (Ширина × Высота × Гц) с валидацией поддерживаемых режимов. Возврат нативного разрешения кнопкой, по `Ctrl+Alt+F7` и автоматически при закрытии `RustClient.exe`. |
| 4 | **Прицел (Crosshair X Style)** | Конструктор click-through оверлея: крест, Т-образный крест, точка, круг, шеврон, комбо «круг + крест». Длина, толщина, зазор, скругление, центральная точка, чёрная обводка, прозрачность, смещение X/Y. Превью с фонами (яркое небо, снег, ночной лес, стена МВК), неограниченные пресеты, экспорт/импорт в строку-код `SLX1;…`, глобальная клавиша `F8`. |
| 5 | **Коды камер (CCTV Station)** | Справочник кодов камер для Computer Station: большая/малая нефтевышки, космодром, аэропорт, город бандитов, мирный город, купол, паромный терминал. Поиск, фильтр по локации, копирование в один клик, динамические шаблоны подводных лабораторий и ракетной шахты, раздел «Мои камеры». |
| 6 | **Калькулятор рейда** | Конструктор целей из нескольких позиций (стена/фундамент/потолок, двери, гаражная и двойная двери, оконная решётка, шкаф TC, автотурель, высокая внешняя стена) в материалах Дерево / Камень / Металл / МВК. Расчёт C4, ракет, HV-ракет, сачелей, бобовок, разрывных 5.56 и сводка ресурсов (сера, порох, уголь, ткань, металл, микросхемы). |
| 7 | **Генетика и скрещивание** | Расчёт родителей для целей `GGGGGG`, `GGGYYY`, `GGGGYY`: до 6 саженцев по 6 генов (G, Y, H, W, X), перебор комбинаций из 2–4 родителей вокруг центрального куста с весами зелёных генов 0.6 и красных 1.0, схема грядки 3×3. |
| 8 | **Система и Сеть** | 8 твиков: схема «Максимальная производительность», отключение Game Bar / Xbox DVR, HAGS (`HwSchMode = 2`), приоритет CPU/IO для `RustClient.exe` через IFEO, отключение акселерации мыши, `Win32PrioritySeparation = 26 (hex)`, отключение алгоритма Нейгла (`TcpAckFrequency = 1`, `TCPNoDelay = 1`), сброс DNS. Авто-экспорт веток реестра в `.reg` и откат. |
| 9 | **Очистка и Параметры запуска Steam** | Генератор строки запуска под железо: `-high -cpuCount=N -exThreads=M -gc.buffer B -nolog` (gс.buffer: 1024 для ≤8 ГБ, 2048 для 16 ГБ, 4096 для ≥32 ГБ), пояснение флагов, копирование, безопасная запись в `localconfig.vdf` с проверкой, что Steam закрыт, и бэкапом `localconfig.vdf.backup`. Очистка кэша шейдеров DirectX, NVIDIA/AMD, `%temp%` и логов/крашей Rust с подсчётом освобождённых МБ. |

## Дизайн-система

- Тема по умолчанию — **Obsidian Rust**: фон `#09090B`, панели `#111114`, ховер `#18181C`, микро-границы `1px solid #222226`, скругления `6px` (карточки) и `4px` (кнопки), акцент `#D95338`, холодный белый `#F4F4F5`.
- Шрифты: `Segoe UI Variable Text, Golos Text, Segoe UI`; моноширинный — `Cascadia Code, IBM Plex Mono, Consolas` с табличными цифрами.
- Векторные иконки (Stroke 1.5px) вместо эмодзи.
- 6 тёмных тем с переключением в реальном времени (подмена `ResourceDictionary` без перезапуска): Obsidian Rust, Pure OLED, Carbon Emerald, Midnight Cobalt, Stealth Amber, Monochrome Slate.
- Нативные WPF-анимации: запуск окна (Opacity 0→1 за 260 мс + масштаб 0.96→1.0 с `CubicEase EaseOut`), микро-анимация отрисовки логотипа, перетекание индикатора вкладок (200 мс `QuinticEase`), переход контента (Opacity + сдвиг по Y на 8px), плавные тумблеры.

## Безопасность и EAC

SLopti **не делает** следующего:

1. Не читает, не пишет и не инжектит код в память `RustClient.exe` — никаких `ReadProcessMemory`, `WriteProcessMemory`, DLL-инжектов, хуков DirectX.
2. Не изменяет и не удаляет файлы `RustClient_Data`, `Bundles`, `EasyAntiCheat` и игровые ассеты.
3. Не создаёт макросы отдачи (no-recoil) и не автоматизирует стрельбу или движение.
4. Оверлей прицела — отдельное прозрачное окно Windows (`Topmost`, `WS_EX_TRANSPARENT` + `WS_EX_LAYERED`, click-through), не взаимодействующее с окном и процессом игры.

Изменяются только пользовательские файлы настроек: `client.cfg`, `keys.cfg` (папка `cfg` Rust) и `localconfig.vdf` Steam — всегда с резервной копией и откатом.

> SLopti не является официальным продуктом Facepunch Studios или Steam. Rust — товарный знак Facepunch Studios LTD.

## Установка

1. Скачайте [SLopti-Setup.exe](https://github.com/kaampoff/SLopti/releases/latest/download/SLopti-Setup.exe).
2. Запустите установщик, выберите папку (по умолчанию `%LocalAppData%\SLopti`), тему по умолчанию, ярлык на рабочем столе и запуск после установки.
3. Установщик распакует `SLopti.exe`, создаст ярлык и зарегистрирует программу в «Параметры → Приложения» Windows (издатель `kaampoff`).
4. Удаление: «Параметры → Приложения → SLopti → Удалить» или `SLopti.exe --uninstall`.

Для твиков, затрагивающих `HKLM` (схема питания, HAGS, приоритет `RustClient.exe`, `Win32PrioritySeparation`, алгоритм Нейгла), нужны права администратора — запустите SLopti от имени администратора или нажмите «Перезапустить от имени администратора» на вкладке «Система и Сеть».

## Сборка из исходников

Требования: Windows 10/11 x64, [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (`dotnet --list-sdks` должен показать `8.0.x`).

```powershell
# из корня репозитория
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Скрипт `build.ps1` выполняет:

1. `dotnet publish` проекта `SLopti` в self-contained single-file (`SLopti.exe`).
2. Встраивание `SLopti.exe` как `EmbeddedResource` в `SLopti.Setup`.
3. Публикацию `SLopti.Setup` в self-contained single-file.
4. Копирование готовых файлов в `dist\`: `SLopti.exe` и `SLopti-Setup.exe`.

Быстрая сборка только основного приложения:

```powershell
dotnet build .\SLopti\SLopti.csproj -c Release
```

## Структура репозитория

```
SLopti.sln
build.ps1                  # сборка SLopti.exe → установщик → dist\SLopti-Setup.exe
SLopti\                    # основное WPF-приложение
  App.xaml(.cs)            # запуск, --uninstall, инициализация тем
  MainWindow.xaml(.cs)     # кастомная рамка, 9 вкладок, статус-бар, хоткеи F8 / Ctrl+Alt+F7
  Styles.xaml              # стили кнопок, полей, скроллбаров, тумблеров и т.д.
  Themes\                  # 6 тем (ResourceDictionary)
  Core\                    # ThemeManager, SettingsStore, BackupService, NativeMethods, Ui, CrosshairSettings и др.
  Services\                # HardwareService (WMI), SteamService, RustConfigService/IO, DisplayService,
                           # LaunchOptionsService, TweaksService, CleanupService, CctvData, RaidData, GeneticsEngine
  Pages\                   # 9 страниц-модулей
SLopti.Setup\              # кастомный WPF-установщик (560×380) с вшитым SLopti.exe
docs\                      # промо-сайт для GitHub Pages (index.html, styles.css, app.js)
dist\                      # результат сборки (SLopti.exe, SLopti-Setup.exe) — не коммитится
```

## Технологии

- C# 12 / .NET 8 (`net8.0-windows`), WPF, `WindowChrome`
- `System.Management` (WMI), `Microsoft.Win32.Registry`, WinAPI P/Invoke (`user32`, `kernel32`)
- `System.Text.Json` для настроек (`%LocalAppData%\SLopti\settings.json`)
- Промо-сайт: чистый HTML5 + CSS3 + Vanilla JS, шрифты Golos Text и IBM Plex Mono (Google Fonts)

## Лицензия

MIT © kaampoff. См. [LICENSE](LICENSE).
