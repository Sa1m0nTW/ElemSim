using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

class DbItem
{
    public string Name { get; set; } = "";
    public int Ilvl { get; set; }
    public string EquipLoc { get; set; } = "";
    public Dictionary<string, double> Stats { get; set; } = new();   // без камней и чар
    public List<string> Effects { get; set; } = new();               // использование, проки
}

static class Data
{
    static readonly string Dir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ElemSim");
    static readonly JsonSerializerOptions Options = new()
        { WriteIndented = true, Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    public static T Read<T>(string file) where T : new()
    {
        var path = Path.Combine(Dir, file);
        if (!File.Exists(path)) return new T();
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options) ?? new T(); }
        catch (JsonException)
        {
            File.Copy(path, path + ".bad", true);   // не теряем повреждённый файл
            return new T();
        }
    }

    public static void Write<T>(string file, T value)
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(Path.Combine(Dir, file), JsonSerializer.Serialize(value, Options));
    }

    // Пополняет базу предметами из выгрузки, возвращает число новых
    public static int Remember(Dictionary<string, DbItem> db, JsonElement items)
    {
        int added = 0;
        foreach (var i in items.EnumerateArray())
        {
            var id = i.GetProperty("link").GetString()!.Split(':')[1];
            if (!db.ContainsKey(id)) added++;
            db[id] = new DbItem
            {
                Name = i.GetProperty("name").GetString()!,
                Ilvl = i.GetProperty("ilvl").GetInt32(),
                EquipLoc = i.GetProperty("equipLoc").GetString()!,
                // пустой набор аддон присылает как {}
                Stats = i.GetProperty("stats").EnumerateObject()
                    .ToDictionary(p => p.Name, p => p.Value.GetDouble()),
                Effects = i.GetProperty("tooltip").EnumerateArray().Select(t => t.GetString()!)
                    .Where(t => t.StartsWith("Использование:") || t.StartsWith("Комплект (")
                        || (t.StartsWith("Если на персонаже:") && t.Length > 80)
                        || t.Contains("(Эпическое"))
                    .ToList()
            };
        }
        return added;
    }
}
