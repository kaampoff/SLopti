namespace SLopti.Services;

/// <summary>Калькулятор генетики Rust: подбор 2–4 родителей вокруг центрального саженца.</summary>
public static class GeneticsEngine
{
    public const string GeneAlphabet = "GYHWX";

    /// <summary>Веса генов: зелёные G/Y/H = 0.6, красные W/X = 1.0.</summary>
    public static double Weight(char gene) => gene switch
    {
        'G' or 'Y' or 'H' => 0.6,
        'W' or 'X' => 1.0,
        _ => 0.6
    };

    public static bool IsGreen(char gene) => gene is 'G' or 'Y' or 'H';

    public static readonly (string Id, string Name, string Pattern, string Description)[] Goals =
    {
        ("GGGGGG", "GGGGGG — максимальная скорость роста", "GGGGGG", "Идеальный посев для быстрого оборота грядок."),
        ("GGGYYY", "GGGYYY — баланс роста и урожая", "GGGYYY", "Классический рабочий геном для фермеров."),
        ("GGGGYY", "GGGGYY — урожай при быстром росте", "GGGGYY", "Больше ягод/плодов без потери темпа.")
    };

    public sealed class Seedling
    {
        public string Name = "";
        public char[] Genes = { 'G', 'G', 'G', 'G', 'G', 'G' };

        public string GeneString => new string(Genes);
        public Seedling Clone() => new() { Name = Name, Genes = (char[])Genes.Clone() };
    }

    public sealed class Combo
    {
        public List<int> ParentIndices = new();
        public string Predicted = "GGGGGG";
        public double MatchPercent;
        public double StabilityPercent;
        public double Score;
    }

    /// <summary>Предсказание генома потомка: по каждой позиции побеждает ген с максимальной суммой весов среди родителей.</summary>
    public static string Predict(IReadOnlyList<Seedling> parents, string targetPattern, out double stability)
    {
        var result = new char[6];
        int unanimous = 0;
        for (int pos = 0; pos < 6; pos++)
        {
            var sums = new Dictionary<char, double>();
            var counts = new Dictionary<char, int>();
            foreach (var p in parents)
            {
                var g = p.Genes[pos];
                sums[g] = sums.GetValueOrDefault(g) + Weight(g);
                counts[g] = counts.GetValueOrDefault(g) + 1;
            }
            if (counts.Count == 1) unanimous++;
            // Побеждает ген с максимальным весом; при равенстве — совпадающий с целью, затем зеленее.
            char best = sums.OrderByDescending(kv => kv.Value)
                            .ThenByDescending(kv => pos < targetPattern.Length && kv.Key == targetPattern[pos])
                            .ThenByDescending(kv => IsGreen(kv.Key))
                            .ThenBy(kv => kv.Key)
                            .First().Key;
            result[pos] = best;
        }
        stability = unanimous / 6.0 * 100.0;
        return new string(result);
    }

    public static double Score(string predicted, string targetPattern)
    {
        double score = 0;
        for (int i = 0; i < 6; i++)
        {
            char g = predicted[i];
            char t = i < targetPattern.Length ? targetPattern[i] : 'G';
            if (g == t) score += 1.0;
            else if (IsGreen(g)) score += 0.45;
            if (!IsGreen(g)) score -= 0.3;
        }
        return score;
    }

    /// <summary>Перебор всех комбинаций родителей размером 2–4, возвращает лучшие (до topCount).</summary>
    public static List<Combo> FindBest(IReadOnlyList<Seedling> seedlings, string targetPattern, int topCount = 3)
    {
        var results = new List<Combo>();
        int n = seedlings.Count;
        if (n < 2) return results;

        for (int size = 2; size <= Math.Min(4, n); size++)
        {
            foreach (var idx in Combinations(n, size))
            {
                var parents = idx.Select(i => seedlings[i]).ToList();
                var predicted = Predict(parents, targetPattern, out double stability);
                var score = Score(predicted, targetPattern);
                double matched = 0;
                for (int i = 0; i < 6; i++) if (predicted[i] == targetPattern[i]) matched++;
                results.Add(new Combo
                {
                    ParentIndices = idx,
                    Predicted = predicted,
                    MatchPercent = matched / 6.0 * 100.0,
                    StabilityPercent = stability,
                    Score = score + matched * 0.1
                });
            }
        }
        return results.OrderByDescending(c => c.Score).ThenByDescending(c => c.StabilityPercent).Take(topCount).ToList();
    }

    private static IEnumerable<List<int>> Combinations(int n, int k)
    {
        var arr = new int[k];
        for (int i = 0; i < k; i++) arr[i] = i;
        while (true)
        {
            yield return arr.ToList();
            int pos = k - 1;
            while (pos >= 0 && arr[pos] == n - k + pos) pos--;
            if (pos < 0) yield break;
            arr[pos]++;
            for (int j = pos + 1; j < k; j++) arr[j] = arr[j - 1] + 1;
        }
    }
}
