using Game.Logic;
using Game.Net;

namespace Game.Server;

/// <summary>Một bản cân bằng đã áp sẵn: pool quân, kỹ năng, kinh tế. Dùng chung (chỉ đọc) cho mọi phòng thuộc nhánh này.</summary>
public sealed class BalanceVariant
{
    public string Name { get; }
    public BalanceDto Dto { get; }
    /// <summary>Pool quân cho Match (quân bị tắt đã bỏ).</summary>
    public IReadOnlyList<UnitDef> Defs { get; }
    public AbilityRegistry Abilities { get; }
    /// <summary>Băm quân sau khi áp – cùng cách client tính (từ điển gồm cả quân bị tắt) để so khớp.</summary>
    public string DefsHash { get; }
    public string Source { get; }

    public BalanceVariant(string name, BalanceDto dto, IReadOnlyList<UnitDef> baseDefs, string source)
    {
        Name = name;
        Source = source;
        Dto = dto;
        Dto.variant = name;
        Defs = dto.ApplyDefs(baseDefs);
        Abilities = AbilityRegistry.CreateDefault();
        dto.ApplyAbilities(Abilities);
        var map = NetUtil.DefsById(baseDefs);
        dto.ApplyDefs(map);
        DefsHash = NetUtil.DefsHash(map.Values);
    }

    /// <summary>Kinh tế mới cho mỗi Match (Economy là object có thể sửa – không chia sẻ giữa phòng).</summary>
    public Economy CreateEconomy() => Dto.CreateEconomy();
}

/// <summary>
/// Remote config tự host: đọc file config cân bằng (định dạng BalanceSim), tuỳ chọn nhánh B để A/B test.
/// Phòng nhanh chia ngẫu nhiên theo AbRatio; phòng riêng luôn dùng nhánh A. Nạp lại được khi đang chạy –
/// phòng mới dùng bản mới, phòng đang chơi giữ bản cũ.
/// </summary>
public sealed class BalanceStore
{
    private readonly IReadOnlyList<UnitDef> _baseDefs;
    private readonly ILogger<BalanceStore> _log;
    private readonly object _sync = new();
    private readonly Random _rng = new();
    private BalanceVariant _a;
    private BalanceVariant _b;

    public string PathA { get; }
    public string PathB { get; }
    /// <summary>Tỉ lệ phòng nhanh dùng nhánh B (0–1).</summary>
    public double AbRatio { get; }

    public BalanceStore(IReadOnlyList<UnitDef> baseDefs, string pathA, string pathB, double abRatio, ILogger<BalanceStore> log)
    {
        _baseDefs = baseDefs;
        _log = log;
        PathA = pathA ?? "";
        PathB = pathB ?? "";
        AbRatio = Math.Clamp(abRatio, 0, 1);
        Reload();
    }

    public BalanceVariant A { get { lock (_sync) return _a; } }
    public BalanceVariant B { get { lock (_sync) return _b; } }

    public BalanceVariant Pick(bool isPrivate)
    {
        lock (_sync)
        {
            if (_b == null || isPrivate) return _a;
            return _rng.NextDouble() < AbRatio ? _b : _a;
        }
    }

    /// <summary>Đọc lại file. Lỗi định dạng → giữ bản đang chạy và ném lỗi cho người gọi.</summary>
    public void Reload()
    {
        var a = Load("a", PathA);
        var b = string.IsNullOrEmpty(PathB) ? null : Load("b", PathB);
        lock (_sync)
        {
            _a = a;
            _b = b;
        }
        _log.LogInformation("Balance A: {Version} ({Hash}) từ {Path}; B: {B}", a.Dto.version, a.Dto.Hash(),
            string.IsNullOrEmpty(a.Source) ? "(mặc định)" : a.Source,
            b == null ? "không" : $"{b.Dto.version} ({b.Dto.Hash()}), tỉ lệ {AbRatio:P0}");
    }

    private BalanceVariant Load(string name, string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            if (!string.IsNullOrEmpty(path)) _log.LogWarning("Không thấy file cân bằng {Path} – dùng dữ liệu gốc", path);
            return new BalanceVariant(name, new BalanceDto { version = "default" }, _baseDefs, "");
        }
        var dto = BalanceDto.FromConfigJson(File.ReadAllText(path));
        if (string.IsNullOrEmpty(dto.version)) dto.version = Path.GetFileNameWithoutExtension(path);
        var known = new HashSet<string>(_baseDefs.Select(d => d.Id));
        foreach (var u in dto.units.Where(u => !known.Contains(u.id)))
            _log.LogWarning("Bản cân bằng {Path} có quân lạ {Id} – bỏ qua", path, u.id);
        return new BalanceVariant(name, dto, _baseDefs, path);
    }

    public object Describe()
    {
        lock (_sync)
            return new
            {
                a = new { version = _a.Dto.version, hash = _a.Dto.Hash(), defsHash = _a.DefsHash, source = _a.Source },
                b = _b == null ? null : new { version = _b.Dto.version, hash = _b.Dto.Hash(), defsHash = _b.DefsHash, source = _b.Source },
                abRatio = _b == null ? 0 : AbRatio,
            };
    }
}
