namespace SLopti.Services;

public sealed class BindPart
{
    public string Label = "";
    public string DefaultKey = "";
    public string Command = "";
}

public sealed class BindFeature
{
    public string Id = "";
    public string Title = "";
    public string Description = "";
    public string Note = "";
    public bool EnabledByDefault = true;
    public List<BindPart> Parts = new();
}

/// <summary>Каталог легальных консольных биндов Rust для keys.cfg. Без макросов отдачи и автоматизации стрельбы.</summary>
public static class PvpBindsData
{
    public static readonly List<BindFeature> Features = new()
    {
        new BindFeature
        {
            Id = "fov", Title = "Комбат-зум (FOV 90 -> 70)", EnabledByDefault = true,
            Description = "Что делает: первая клавиша сужает graphics.fov с 90 до 70 для точного выцеливания голов на дистанции, вторая возвращает обзор 90.",
            Note = "Внимание: в Rust FOV не удерживается одной клавишей, поэтому бинд состоит из двух клавиш - «приблизить» и «вернуть». По умолчанию это боковые кнопки мыши mouse4 и mouse5.",
            Parts =
            {
                new BindPart { Label = "Приблизить (FOV 70)", DefaultKey = "mouse4", Command = "graphics.fov 70" },
                new BindPart { Label = "Вернуть (FOV 90)", DefaultKey = "mouse5", Command = "graphics.fov 90" }
            }
        },
        new BindFeature
        {
            Id = "vm", Title = "Приближение и отдаление рук (Viewmodel)", EnabledByDefault = true,
            Description = "Что делает: первая клавиша уменьшает масштаб рук и оружия (graphics.vm_fov_scale 0.5) - оружие не закрывает пол-экрана при беге; вторая возвращает масштаб 1.",
            Note = "Внимание: две клавиши, как и у комбат-зума. Если F6 или F7 у вас заняты - переназначьте на свободные.",
            Parts =
            {
                new BindPart { Label = "Убрать оружие с экрана (0.5)", DefaultKey = "f6", Command = "graphics.vm_fov_scale 0.5" },
                new BindPart { Label = "Вернуть (1.0)", DefaultKey = "f7", Command = "graphics.vm_fov_scale 1" }
            }
        },
        new BindFeature
        {
            Id = "autosprint", Title = "Автобег + автоспринт", EnabledByDefault = true,
            Description = "Что делает: одно нажатие включает бег и спринт (forward;sprint). Повторное нажатие останавливает бег.",
            Note = "Побочный эффект: нет. Классический бинд на клавишу = (знак равно) в Rust.",
            Parts = { new BindPart { Label = "Бег и спринт", DefaultKey = "=", Command = "+forward;+sprint" } }
        },
        new BindFeature
        {
            Id = "autofarm", Title = "Автоатака и автофарм", EnabledByDefault = true,
            Description = "Что делает: одно нажатие выполняет удар и присед (attack;duck). Удобно для долгого долбления камней, деревьев или мягкой стороны стены без зажатия мыши.",
            Note = "Внимание: каждое нажатие переключает присед, поэтому в бою случайно не нажимайте. Это обычная консольная команда, а не макрос.",
            Parts = { new BindPart { Label = "Удар и присед", DefaultKey = "f4", Command = "attack;duck" } }
        },
        new BindFeature
        {
            Id = "med", Title = "Умный автохил (Instant Med)", EnabledByDefault = true,
            Description = "Что делает: выбирает медицинский предмет из указанного слота хотбара и сразу применяет его.",
            Note = "Внимание: в слоте должен лежать бинт или шприц. Если слот занят другим предметом, бинд просто выберет его.",
            Parts = { new BindPart { Label = "Применить аптечку", DefaultKey = "f3", Command = "slot{slot};+attack" } }
        },
        new BindFeature
        {
            Id = "crouchjump", Title = "Супер-прыжок / подсадка (Crouch Jump)", EnabledByDefault = true,
            Description = "Что делает: одновременно прыгает и приседает (+jump;+duck) - проще запрыгивать на ящики, подоконники и высокие уступы.",
            Note = "Побочный эффект: нет, стандартный бинд.",
            Parts = { new BindPart { Label = "Прыжок с подсадкой", DefaultKey = "v", Command = "+jump;+duck" } }
        },
        new BindFeature
        {
            Id = "hoverloot", Title = "Быстрый лут (Hover Loot)", EnabledByDefault = true,
            Description = "Что делает: удерживая клавишу, вы забираете предметы под прицелом без открытия инвентаря (+hoverloot).",
            Note = "Побочный эффект: нет. По умолчанию в Rust этот бинд не назначен.",
            Parts = { new BindPart { Label = "Забирать лут под прицелом", DefaultKey = "h", Command = "+hoverloot" } }
        },
        new BindFeature
        {
            Id = "kill", Title = "Мгновенный суицид (kill)", EnabledByDefault = false,
            Description = "Что делает: сразу убивает персонажа (kill) - чтобы быстро возродиться в другом месте после неудачного рейда или застревания.",
            Note = "Внимание: клавиша должна быть подальше от боевых. По умолчанию End, и бинд выключен - включите переключателем, если нужен.",
            Parts = { new BindPart { Label = "Суицид", DefaultKey = "end", Command = "kill" } }
        },
        new BindFeature
        {
            Id = "music", Title = "Музыка: выкл / вкл", EnabledByDefault = false,
            Description = "Что делает: первая клавиша выключает музыку (audio.music_volume 0), вторая включает громкость 1.",
            Note = "Побочный эффект: нет. Бинд выключен по умолчанию - назначьте клавиши и включите переключателем.",
            Parts =
            {
                new BindPart { Label = "Выключить музыку", DefaultKey = "", Command = "audio.music_volume 0" },
                new BindPart { Label = "Включить музыку", DefaultKey = "", Command = "audio.music_volume 1" }
            }
        },
        new BindFeature
        {
            Id = "voice", Title = "Голосовой чат: выкл / вкл", EnabledByDefault = false,
            Description = "Что делает: первая клавиша обнуляет громкость голосового чата (voice.volume 0), вторая возвращает громкость 1.",
            Note = "Внимание: если на вашем клиенте команда voice.volume не сработает, отключите голосовой чат в настройках игры. Бинд выключен по умолчанию.",
            Parts =
            {
                new BindPart { Label = "Выключить голосовой чат", DefaultKey = "", Command = "voice.volume 0" },
                new BindPart { Label = "Включить голосовой чат", DefaultKey = "", Command = "voice.volume 1" }
            }
        }
    };
}
