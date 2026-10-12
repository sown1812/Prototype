using System.Text.Json;
using System.Text.Json.Serialization;
using Game.Logic;
using Game.Server;

namespace Game.Balance;

/// <summary>Toàn bộ số cân bằng của một phiên bản: chỉ số quân, tham số kỹ năng, kinh tế.</summary>
public sealed class BalanceConfig
{
    public string Version { get; set; } = "base";
    public EconomyConfig Economy { get; set; } = new();
    public List<UnitConfig> Units { get; set; } = new();
    public SortedDictionary<string, AbilityConfig> Abilities { get; set; } = new();

    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Config gốc = UnitData .asset + số mặc định trong code.</summary>
    public static BalanceConfig FromProject(string unitsDir)
    {
        var cfg = new BalanceConfig();
        foreach (var d in UnitDataLoader.Load(unitsDir))
            cfg.Units.Add(new UnitConfig
            {
                Id = d.Id, Name = d.Name, Attack = d.Attack, Health = d.Health,
                Tier = d.Tier, Ability = d.AbilityId, Zodiac = d.IsZodiac,
            });
        foreach (var a in AbilityRegistry.CreateDefault().All)
            cfg.Abilities[a.Id] = new AbilityConfig { Value = a.Value, Count = a.Count };
        var eco = new Economy();
        cfg.Economy = new EconomyConfig
        {
            UnitCost = eco.UnitCost, SellValue = eco.SellValue, RerollCost = eco.RerollCost,
            FoodCost = eco.FoodCost, GoldPerRound = eco.GoldPerRound, LossDamage = eco.LossDamage,
        };
        return cfg;
    }

    public static BalanceConfig Load(string path) =>
        JsonSerializer.Deserialize<BalanceConfig>(File.ReadAllText(path), Json);

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
    }

    public List<UnitDef> BuildDefs()
    {
        var list = new List<UnitDef>();
        foreach (var u in Units)
            if (u.Enabled) list.Add(new UnitDef(u.Id, u.Name, u.Attack, u.Health, u.Tier, u.Ability, u.Zodiac));
        return list;
    }

    /// <summary>Registry mới (mỗi ván một cái) đã áp tham số kỹ năng.</summary>
    public AbilityRegistry BuildAbilities()
    {
        var r = AbilityRegistry.CreateDefault();
        foreach (var (id, p) in Abilities)
        {
            var a = r.Get(id);
            if (a == null) continue;
            a.Value = p.Value;
            a.Count = p.Count;
        }
        return r;
    }

    public Economy BuildEconomy() => new()
    {
        UnitCost = Economy.UnitCost, SellValue = Economy.SellValue, RerollCost = Economy.RerollCost,
        FoodCost = Economy.FoodCost, GoldPerRound = Economy.GoldPerRound, LossDamage = Economy.LossDamage,
    };
}

public sealed class UnitConfig
{
    public string Id { get; set; }
    public string Name { get; set; }
    public int Attack { get; set; }
    public int Health { get; set; }
    public int Tier { get; set; }
    public string Ability { get; set; } = "";
    public bool Zodiac { get; set; }
    /// <summary>false = bỏ khỏi pool (thử roster).</summary>
    public bool Enabled { get; set; } = true;
    /// <summary>true = optimizer không được đổi quân này.</summary>
    public bool Locked { get; set; }
}

public sealed class AbilityConfig
{
    public int Value { get; set; }
    public int Count { get; set; }
    public bool Locked { get; set; }
}

public sealed class EconomyConfig
{
    public int UnitCost { get; set; }
    public int SellValue { get; set; }
    public int RerollCost { get; set; }
    public int FoodCost { get; set; }
    public int GoldPerRound { get; set; }
    public int[] LossDamage { get; set; }
}
