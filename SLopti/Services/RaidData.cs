namespace SLopti.Services;

/// <summary>Данные рейд-калькулятора: прочность целей и стоимость взрывчатки в Rust.</summary>
public static class RaidData
{
    public enum Target
    {
        Wall,            // Стена / фундамент / потолок
        Door,            // Обычная дверь
        GarageDoor,      // Гаражная дверь
        DoubleDoor,      // Двойная дверь
        WindowBars,      // Оконная решётка
        ToolCupboard,    // Шкаф с инструментами (TC)
        AutoTurret,      // Автотурель
        HighExternalWall // Высокая внешняя стена
    }

    public enum Material { Wood, Stone, Metal, Armored }

    public static readonly string[] TargetNames =
    {
        "Стена / фундамент / потолок",
        "Обычная дверь",
        "Гаражная дверь",
        "Двойная дверь",
        "Оконная решётка",
        "Шкаф с инструментами (TC)",
        "Автотурель",
        "Высокая внешняя стена"
    };

    public static readonly string[] MaterialNames = { "Дерево", "Камень", "Металл", "МВК / Армор" };

    /// <summary>Прочность (HP) по типу цели и материалу [target, material].</summary>
    private static readonly int[,] Hp =
    {
        // Wood, Stone, Metal, Armored
        { 250,  500,  750, 2000 }, // Wall
        { 200,  250,  250,  800 }, // Door
        { 750, 1000, 1500, 1500 }, // GarageDoor
        { 400,  500,  500,  800 }, // DoubleDoor
        { 150,  200,  250,  500 }, // WindowBars
        { 250,  250,  250,  500 }, // ToolCupboard
        { 300,  400,  500,  500 }, // AutoTurret
        { 500,  750, 1000, 1500 }  // HighExternalWall
    };

    public static int GetHp(Target t, Material m) => Hp[(int)t, (int)m];

    public sealed class Explosive
    {
        public string Id = "";
        public string Name = "";
        public double Damage;
        // ресурсы на 1 единицу взрывчатки
        public double Sulfur;
        public double Gunpowder;
        public double Charcoal;
        public double Cloth;     // ТНК (ткань)
        public double Metal;
        public double Circuits;  // Микросхемы (теххлам)
    }

    /// <summary>Урон по строениям (hard side) и стоимость крафта 1 единицы.</summary>
    public static readonly List<Explosive> Explosives = new()
    {
        new Explosive { Id = "c4", Name = "C4", Damage = 550, Sulfur = 2100, Gunpowder = 200, Charcoal = 4000, Cloth = 5, Metal = 200, Circuits = 2 },
        new Explosive { Id = "rocket", Name = "Ракета", Damage = 275, Sulfur = 1400, Gunpowder = 140, Charcoal = 2800, Cloth = 0, Metal = 0, Circuits = 0 },
        new Explosive { Id = "hv", Name = "Скоростная ракета (HV)", Damage = 337, Sulfur = 700, Gunpowder = 70, Charcoal = 1400, Cloth = 0, Metal = 0, Circuits = 0 },
        new Explosive { Id = "satchel", Name = "Сачель", Damage = 50, Sulfur = 480, Gunpowder = 48, Charcoal = 960, Cloth = 0, Metal = 0, Circuits = 0 },
        new Explosive { Id = "beancan", Name = "Бобовка", Damage = 22, Sulfur = 60, Gunpowder = 6, Charcoal = 120, Cloth = 0, Metal = 0, Circuits = 0 },
        new Explosive { Id = "ammo556", Name = "Разрывные 5.56", Damage = 7.5, Sulfur = 55, Gunpowder = 5, Charcoal = 100, Cloth = 0, Metal = 5, Circuits = 0 }
    };

    public static int CountFor(Explosive e, int hp) => Math.Max(1, (int)Math.Ceiling(hp / e.Damage));
}
