namespace SLopti.Services;

public enum CvarKind
{
    IntRange,
    FloatRange,
    Bool,
    Choice,
    Text
}

public sealed class CvarDef
{
    public string Key = "";
    public string Title = "";
    public string Group = ""; // threads | graphics | effects | audio
    public string Description = "";
    public CvarKind Kind;
    public double Min;
    public double Max;
    public double Step = 1;
    public string Default = "";
    public string[] Options = Array.Empty<string>();
    public string[] OptionLabels = Array.Empty<string>();
}

/// <summary>Каталог 50 игровых параметров client.cfg с человеческими описаниями влияния на FPS и картинку.</summary>
public static class RustCvarCatalog
{
    public static readonly (string id, string title)[] Groups =
    {
        ("presets", "Пресеты"),
        ("threads", "Потоки и память"),
        ("graphics", "Графика и LOD"),
        ("effects", "Освещение и эффекты"),
        ("audio", "Звук, сеть и камера"),
        ("raw", "Весь client.cfg")
    };

    public static readonly List<CvarDef> All = Build();

    public static CvarDef Find(string key) => All.FirstOrDefault(c => string.Equals(c.Key, key, StringComparison.OrdinalIgnoreCase));

    private static List<CvarDef> Build()
    {
        var list = new List<CvarDef>
        {
            // ==================== ПОТОКИ И ПАМЯТЬ ====================
            new CvarDef
            {
                Key = "gc.buffer", Title = "Буфер сборщика мусора", Group = "threads", Kind = CvarKind.Choice,
                Options = new[] { "1024", "2048", "4096" },
                OptionLabels = new[] { "1024 МБ - для 8 ГБ ОЗУ", "2048 МБ - для 16 ГБ ОЗУ", "4096 МБ - для 32 ГБ ОЗУ и больше" },
                Default = "2048",
                Description = "Больший буфер реже запускает сборку мусора - меньше микрофризов. Слишком большой на 8 ГБ ОЗУ отнимает память у игры."
            },
            new CvarDef
            {
                Key = "gc.interval", Title = "Интервал сборки мусора, с", Group = "threads", Kind = CvarKind.IntRange, Min = 60, Max = 300, Step = 10, Default = "120",
                Description = "Как часто сборщик мусора просыпается. 120 секунд - оптимум: реже - меньше просадок FPS."
            },
            new CvarDef
            {
                Key = "global.maxthreads", Title = "Максимум потоков игры", Group = "threads", Kind = CvarKind.IntRange, Min = 1, Max = 32, Step = 1, Default = "8",
                Description = "Сколько потоков Rust может занять. Ставьте по числу логических потоков CPU, но не больше 16."
            },
            new CvarDef
            {
                Key = "physics.steps", Title = "Шагов физики в секунду", Group = "threads", Kind = CvarKind.Choice,
                Options = new[] { "30", "60" },
                OptionLabels = new[] { "30 - меньше нагрузки на CPU", "60 - стандарт, плавнее" },
                Default = "60",
                Description = "Влияет на плавность физики и Ragdoll. 60 - стандарт, 30 экономит процессор."
            },
            new CvarDef
            {
                Key = "player.recoilcomp", Title = "Встроенная компенсация возврата прицела", Group = "threads", Kind = CvarKind.Bool, Default = "True",
                Description = "Легальная настройка движка: камера сама частично возвращает прицел после выстрела. Это не макрос, а параметр игры."
            },
            new CvarDef
            {
                Key = "input.holdtime", Title = "Задержка удержания в меню действий, с", Group = "threads", Kind = CvarKind.FloatRange, Min = 0.1, Max = 0.5, Step = 0.05, Default = "0.2",
                Description = "Ускоряет круговое меню действий (зажмите E). Чем меньше значение, тем быстрее открывается меню."
            },
            new CvarDef
            {
                Key = "client.headlerp", Title = "Плавность возврата головы после Alt-осмотра", Group = "threads", Kind = CvarKind.FloatRange, Min = 1, Max = 10, Step = 1, Default = "8",
                Description = "Чем меньше значение, тем быстрее камера возвращается за спину после Alt-осмотра. 2-4 - для PvP."
            },
            new CvarDef
            {
                Key = "headlerp_inertia", Title = "Инерция возврата головы", Group = "threads", Kind = CvarKind.Bool, Default = "False",
                Description = "False отключает инерцию: камера возвращается без «доезда» после Alt-осмотра."
            },

            // ==================== ГРАФИКА И LOD ====================
            new CvarDef
            {
                Key = "graphics.quality", Title = "Общее качество графики", Group = "graphics", Kind = CvarKind.Choice,
                Options = new[] { "0", "1", "2", "3", "4", "5", "6" },
                OptionLabels = new[] { "0 - минимальное (максимум FPS)", "1 - низкое", "2 - сбалансированное", "3 - среднее", "4 - высокое", "5 - очень высокое", "6 - максимальное" },
                Default = "2",
                Description = "Главный переключатель качества. 0 - максимум FPS, 2 - баланс, 4-6 - красивая картинка."
            },
            new CvarDef
            {
                Key = "terrain.quality", Title = "Детализация рельефа, %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 100, Step = 5, Default = "50",
                Description = "Точность ландшафта. 0-50 упрощает камни и землю, но рисует их быстрее."
            },
            new CvarDef
            {
                Key = "grass.quality", Title = "Трава, %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 100, Step = 5, Default = "30",
                Description = "Плотность и дальность травы. 0-25 заметно поднимает FPS в полях и убирает визуальный шум."
            },
            new CvarDef
            {
                Key = "decor.quality", Title = "Декор (кусты, ветки, мусор), %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 100, Step = 5, Default = "50",
                Description = "Мелкие объекты окружения. Снижение уменьшает нагрузку на CPU и убирает лишние ориентиры."
            },
            new CvarDef
            {
                Key = "particle.quality", Title = "Частицы (огонь, дым, искры), %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 100, Step = 5, Default = "50",
                Description = "Количество и качество эффектов. 25-50 убирает просадки во время рейдов и взрывов."
            },
            new CvarDef
            {
                Key = "object.quality", Title = "Детализация объектов, %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 200, Step = 10, Default = "100",
                Description = "Насколько подробно прорисовываются объекты мира. 100 - стандарт, ниже - проще сетки."
            },
            new CvarDef
            {
                Key = "building.quality", Title = "Детализация строений, %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 100, Step = 10, Default = "100",
                Description = "Упрощает стены и постройки на дистанции. 50-75 помогает в плотной застройке."
            },
            new CvarDef
            {
                Key = "tree.quality", Title = "Деревья, %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 200, Step = 10, Default = "100",
                Description = "Детализация и плотность деревьев. 25-50 повышает FPS в лесах и не мешает замечать противников."
            },
            new CvarDef
            {
                Key = "mesh.quality", Title = "Качество моделей (игроки, оружие), %", Group = "graphics", Kind = CvarKind.IntRange, Min = 0, Max = 200, Step = 10, Default = "100",
                Description = "Ниже 100 упрощает модели игроков. Для PvP не опускайте ниже 100, чтобы силуэты оставались читаемыми."
            },
            new CvarDef
            {
                Key = "graphics.lodbias", Title = "Смещение LOD", Group = "graphics", Kind = CvarKind.FloatRange, Min = 0.25, Max = 5, Step = 0.25, Default = "1",
                Description = "Когда объекты переходят на упрощённую модель. Больше 1 - сильнее упрощение на дистанции (выше FPS), меньше - дольше держится детальная модель."
            },
            new CvarDef
            {
                Key = "graphics.drawdistance", Title = "Дальность прорисовки", Group = "graphics", Kind = CvarKind.IntRange, Min = 500, Max = 2500, Step = 50, Default = "1500",
                Description = "Насколько далеко виден мир. 1000-1500 - оптимум для PvP, 2500 - максимум обзора ценой FPS."
            },
            new CvarDef
            {
                Key = "graphics.fov", Title = "Угол обзора (FOV)", Group = "graphics", Kind = CvarKind.IntRange, Min = 70, Max = 90, Step = 1, Default = "90",
                Description = "90 - максимальный обзор для PvP. Меньше 90 - картинка крупнее, но периферия хуже видна."
            },
            new CvarDef
            {
                Key = "graphics.vm_fov_scale", Title = "Масштаб рук и оружия", Group = "graphics", Kind = CvarKind.FloatRange, Min = 0.1, Max = 1.5, Step = 0.05, Default = "1",
                Description = "Меньше 1 - оружие компактнее и не закрывает пол-экрана. 0.5-0.7 - популярный PvP-вариант."
            },
            new CvarDef
            {
                Key = "graphics.vm_horizontal_flip", Title = "Зеркальное отражение рук (левая/правая)", Group = "graphics", Kind = CvarKind.Bool, Default = "False",
                Description = "Меняет сторону, с которой видно оружие. На прицеливание не влияет, но помогает, если оружие закрывает центр экрана."
            },

            // ==================== ОСВЕЩЕНИЕ И ЭФФЕКТЫ ====================
            new CvarDef
            {
                Key = "graphics.shadowdistance", Title = "Дальность теней", Group = "effects", Kind = CvarKind.IntRange, Min = 0, Max = 1000, Step = 50, Default = "150",
                Description = "0 полностью выключает тени - заметный прирост FPS. 100-200 - компромисс."
            },
            new CvarDef
            {
                Key = "graphics.shadowmode", Title = "Режим теней", Group = "effects", Kind = CvarKind.Choice,
                Options = new[] { "0", "1", "2" },
                OptionLabels = new[] { "0 - выключены", "1 - простые", "2 - качественные" },
                Default = "1",
                Description = "Способ расчёта теней. 0 - самый быстрый, 2 - красиво, но дорого."
            },
            new CvarDef
            {
                Key = "graphics.shadowcascades", Title = "Каскады теней", Group = "effects", Kind = CvarKind.IntRange, Min = 0, Max = 4, Step = 1, Default = "2",
                Description = "Количество слоёв теней. Больше - плавнее переход, меньше - быстрее."
            },
            new CvarDef
            {
                Key = "graphics.shadowlights", Title = "Тени от источников света", Group = "effects", Kind = CvarKind.IntRange, Min = 0, Max = 3, Step = 1, Default = "1",
                Description = "Сколько источников света отбрасывают тени (фонари, костры). 0 - отключить полностью."
            },
            new CvarDef
            {
                Key = "graphics.grassshadows", Title = "Тени от травы", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Тени от травы почти не заметны, но стоят FPS. Рекомендуется выключить."
            },
            new CvarDef
            {
                Key = "graphics.contactshadows", Title = "Контактные тени", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Маленькие тени под ногами и предметами. Лёгкий эффект, можно выключить."
            },
            new CvarDef
            {
                Key = "water.quality", Title = "Качество воды", Group = "effects", Kind = CvarKind.Choice,
                Options = new[] { "0", "1", "2" },
                OptionLabels = new[] { "0 - выключена", "1 - низкое", "2 - высокое" },
                Default = "0",
                Description = "Прорисовка воды и волн. 0 ускоряет сцену у океана и рек."
            },
            new CvarDef
            {
                Key = "water.reflections", Title = "Отражения в воде", Group = "effects", Kind = CvarKind.Choice,
                Options = new[] { "0", "1", "2" },
                OptionLabels = new[] { "0 - выключены", "1 - простые", "2 - детальные" },
                Default = "0",
                Description = "Отражения объектов на воде - один из самых дорогих эффектов. 0 даёт заметный прирост FPS."
            },
            new CvarDef
            {
                Key = "effects.aa", Title = "Сглаживание (AA)", Group = "effects", Kind = CvarKind.Choice,
                Options = new[] { "0", "1", "2", "3" },
                OptionLabels = new[] { "0 - выключено", "1 - FXAA", "2 - SMAA", "3 - TAA" },
                Default = "0",
                Description = "Убирает «лесенки». Для PvP лучше 0 или 1: TAA размывает силуэты."
            },
            new CvarDef
            {
                Key = "effects.maxgibs", Title = "Максимум гибсов (куски тел), шт", Group = "effects", Kind = CvarKind.IntRange, Min = 0, Max = 1000, Step = 50, Default = "100",
                Description = "Сколько кусков остаётся после взрыва. 0 - меньше лагов в массовых боях."
            },
            new CvarDef
            {
                Key = "graphics.dof", Title = "Глубина резкости (DOF)", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Размытие дальнего плана. Тратит GPU и мешает замечать детали - выключите."
            },
            new CvarDef
            {
                Key = "graphics.bloom", Title = "Свечение (Bloom)", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Свечение ярких источников света. Красиво, но мылит картинку и снижает FPS."
            },
            new CvarDef
            {
                Key = "graphics.shafts", Title = "Лучи света (God rays)", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Световые лучи от солнца. Заметно нагружают GPU - выключайте для PvP."
            },
            new CvarDef
            {
                Key = "graphics.vignette", Title = "Виньетка", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Затемнение краёв экрана. Влияет только на вид, на FPS не влияет."
            },
            new CvarDef
            {
                Key = "graphics.ssao", Title = "Контактное затенение (SSAO)", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Мягкие тени в углах и стыках. Добавляет глубину картинке, но стоит несколько кадров."
            },
            new CvarDef
            {
                Key = "graphics.motionblur", Title = "Размытие в движении", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Смазывает картинку при повороте камеры. Для PvP выключайте."
            },
            new CvarDef
            {
                Key = "graphics.chromaticaberration", Title = "Хроматические аберрации", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Цветные «двойники» по краям экрана. Только постэффект, лучше выключить."
            },
            new CvarDef
            {
                Key = "graphics.lensdirt", Title = "Загрязнения объектива", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Блики и грязь на «стекле камеры». Снижает читаемость - выключайте."
            },
            new CvarDef
            {
                Key = "graphics.branding", Title = "Логотип и брендинг в интерфейсе", Group = "effects", Kind = CvarKind.Bool, Default = "False",
                Description = "Служебные логотипы и подписи в интерфейсе. На FPS не влияет."
            },

            // ==================== ЗВУК, СЕТЬ И КАМЕРА ====================
            new CvarDef
            {
                Key = "audio.speakers", Title = "Конфигурация акустики", Group = "audio", Kind = CvarKind.Choice,
                Options = new[] { "2", "5", "7" },
                OptionLabels = new[] { "2 - стерео", "5 - 5.1", "7 - 7.1" },
                Default = "2",
                Description = "При 5.1/7.1 шаги и выстрелы позиционируются точнее, если у вас соответствующая гарнитура."
            },
            new CvarDef
            {
                Key = "audio.voices", Title = "Максимум одновременных голосов", Group = "audio", Kind = CvarKind.IntRange, Min = 32, Max = 128, Step = 16, Default = "64",
                Description = "Сколько звуков может играть одновременно. 32-48 снижает нагрузку, 96-128 - для точного позиционирования."
            },
            new CvarDef
            {
                Key = "voice.loopback", Title = "Эхо собственного голоса", Group = "audio", Kind = CvarKind.Bool, Default = "False",
                Description = "True - вы слышите себя в гарнитуре. False - меньше отвлекает во время боя."
            },
            new CvarDef
            {
                Key = "voice.volume", Title = "Громкость голосового чата", Group = "audio", Kind = CvarKind.FloatRange, Min = 0, Max = 1, Step = 0.1, Default = "1",
                Description = "0 - полностью выключить голосовой чат, 1 - полная громкость."
            },
            new CvarDef
            {
                Key = "audio.music_volume", Title = "Громкость музыки", Group = "audio", Kind = CvarKind.FloatRange, Min = 0, Max = 1, Step = 0.1, Default = "1",
                Description = "0 - выключить меню-музыку и радио, чтобы не отвлекала."
            },
            new CvarDef
            {
                Key = "net.limit", Title = "Ограничение сетевого трафика", Group = "audio", Kind = CvarKind.Text, Default = "-1",
                Description = "-1 - без ограничений. Оставьте -1, если только у вас не очень медленный интернет."
            },
            new CvarDef
            {
                Key = "client.tickrate", Title = "Частота сетевых обновлений клиента", Group = "audio", Kind = CvarKind.Choice,
                Options = new[] { "30", "60" },
                OptionLabels = new[] { "30 - совместимо со всеми серверами", "60 - чаще обновления, если сервер поддерживает" },
                Default = "30",
                Description = "30 - стандарт Rust. 60 может дать более отзывчивую стрельбу на серверах с высоким тикрейтом."
            },
            new CvarDef
            {
                Key = "input.sensitivity", Title = "Чувствительность мыши", Group = "audio", Kind = CvarKind.FloatRange, Min = 0.05, Max = 2, Step = 0.05, Default = "0.5",
                Description = "Базовая чувствительность игры. На FPS не влияет, но удобно подправить вместе с биндами."
            },
            new CvarDef
            {
                Key = "client.clampfov", Title = "Ограничение FOV значениями 60-90", Group = "audio", Kind = CvarKind.Bool, Default = "True",
                Description = "Не даёт выставить FOV вне диапазона 60-90, чтобы руки и оружие не искажались на широких углах."
            }
        };
        return list;
    }
}
