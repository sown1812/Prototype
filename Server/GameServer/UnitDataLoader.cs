using System.Text.RegularExpressions;
using Game.Logic;

namespace Game.Server;

/// <summary>Đọc UnitData (.asset YAML của Unity) để server dùng đúng chỉ số như client.</summary>
public static class UnitDataLoader
{
    public static List<UnitDef> Load(string unitsDir)
    {
        var list = new List<UnitDef>();
        foreach (var path in Directory.GetFiles(unitsDir, "*.asset").OrderBy(p => p, StringComparer.Ordinal))
        {
            var text = File.ReadAllText(path);
            string F(string key) => Regex.Match(text, "^  " + key + ": ?(.*)$", RegexOptions.Multiline).Groups[1].Value.Trim();
            if (string.IsNullOrEmpty(F("id"))) continue;
            list.Add(new UnitDef(F("id"), F("displayName"), int.Parse(F("attack")), int.Parse(F("health")),
                int.Parse(F("tier")), F("abilityId"), F("zodiac") == "1"));
        }
        return list;
    }
}
