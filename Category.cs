using System;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

static class Category
{
    const double SpPerPoint = 2.3, Constellation = 46, OneHandEnchant = 94, TwoHandEnchant = 121;

    // максимум плюсов у категорий 7..1; каждый шаг = 10 очков
    static readonly (int cat, int pluses)[] Ladder =
        { (7, 1), (6, 2), (5, 3), (4, 4), (3, 5), (2, 6), (1, 7) };

    // СПД с надетых вещей: статы, камни, чары, активные бонусы гнёзд
    public static double GearSp(JsonElement items)
    {
        double sum = 0;
        foreach (var item in items.EnumerateArray())
        {
            bool bonus = item.TryGetProperty("socketBonus", out var b) && b.ValueKind == JsonValueKind.True;
            var type = item.GetProperty("equipLoc").GetString();
            foreach (var line in item.GetProperty("tooltip").EnumerateArray().Select(t => t.GetString()!))
            {
                var m = Regex.Match(line, @"^(?:\+(\d+) к силе заклинаний|Если на персонаже: Увеличивает силу заклинаний на (\d+)\.)");
                if (m.Success) sum += double.Parse(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value);

                m = Regex.Match(line, @"^При соответствии цвета: \+(\d+) к силе заклинаний");
                if (m.Success && bonus) sum += double.Parse(m.Groups[1].Value);

                // чара на оружии приходит без числа
                if (line.StartsWith("Зачарование: Сила заклинаний"))
                    sum += type == "INVTYPE_2HWEAPON" ? TwoHandEnchant : OneHandEnchant;
            }
        }
        return sum;
    }

    public static string Describe(double totalSp, JsonElement items)
    {
        double extra = totalSp - GearSp(items) - Constellation;
        int points = (int)Math.Round(extra / SpPerPoint);
        int step = (int)Math.Round(points / 10.0);

        string name = "не определена";
        int n = 0;
        foreach (var (cat, pluses) in Ladder)
            for (int p = 0; p <= pluses; p++)
                if (++n == step) name = cat + new string('+', p);

        var text = $"Категория: {name}   (усиления: {extra:F0} СПД = {points} очков)";
        if (Math.Abs(points - step * 10) > 1)
            text += "\nЧисло не кратно 10: проверьте чары, баффы и распределение очков.";
        return text;
    }
}
