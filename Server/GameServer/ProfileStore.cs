using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Game.Logic;
using Game.Net;

namespace Game.Server;

public sealed class ProfileRecord
{
    /// <summary>Id công khai = 10 ký tự đầu SHA-256 của khoá bí mật client gửi.</summary>
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Rating { get; set; } = Game.Logic.Rating.Start;
    public int Games { get; set; }
    public int Firsts { get; set; }
    public int TopTwo { get; set; }
    public DateTime LastPlayedUtc { get; set; }
}

public sealed class MatchRecordPlayer
{
    public string ProfileId { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsBot { get; set; }
    public int Placement { get; set; }
    public int RatingBefore { get; set; }
    public int RatingAfter { get; set; }
    public UnitDto[] Board { get; set; } = Array.Empty<UnitDto>();
    /// <summary>TFT: tướng trên sân cuối ván, dạng "id*sao".</summary>
    public string[] Champions { get; set; } = Array.Empty<string>();
}

/// <summary>Một ghế khi kết thúc ván. Placement 1 = nhất.</summary>
public sealed record SeatResult(string PlayerId, string ProfileId, string Name, bool IsBot, int Placement, UnitDto[] Board, string[] Champions);

public sealed class MatchRecord
{
    public string RoomId { get; set; } = "";
    public bool IsPrivate { get; set; }
    public DateTime FinishedUtc { get; set; }
    public int Rounds { get; set; }
    public List<MatchRecordPlayer> Players { get; set; } = new();
}

/// <summary>Kết quả tính rank của một người thật sau ván.</summary>
public readonly record struct RatingChange(int Before, int After);

/// <summary>
/// Hồ sơ rank + lịch sử trận, lưu JSON trong thư mục dữ liệu (ghi đè nguyên tử sau mỗi ván).
/// Chỉ phòng nhanh tính rank; phòng riêng vẫn ghi lịch sử. Người không gửi khoá hồ sơ thì không được tính.
/// </summary>
public sealed class ProfileStore
{
    public const int MaxHistory = 1000;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false, IncludeFields = true };

    private readonly object _sync = new();
    private readonly Dictionary<string, ProfileRecord> _profiles = new();
    private readonly List<MatchRecord> _history = new();
    private readonly string _dir;
    private readonly ILogger _log;

    public ProfileStore(string dataDir, ILogger log)
    {
        _dir = dataDir;
        _log = log;
        Load();
    }

    public static string PublicId(string profileKey)
    {
        if (string.IsNullOrWhiteSpace(profileKey)) return "";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(profileKey.Trim()));
        return Convert.ToHexString(hash)[..10].ToLowerInvariant();
    }

    public int RatingOf(string profileId)
    {
        lock (_sync) return !string.IsNullOrEmpty(profileId) && _profiles.TryGetValue(profileId, out var p) ? p.Rating : Rating.Start;
    }

    /// <summary>Ghi kết quả ván SAP 4 người; tính rank nếu ranked. Trả thay đổi điểm theo playerId (chỉ người có hồ sơ).</summary>
    public Dictionary<string, RatingChange> RecordMatch(Match match, string roomId, bool ranked, Func<string, string> profileOf) =>
        RecordMatch(match.Players.Select(p => new SeatResult(p.Id, p.IsBot ? "" : profileOf(p.Id), p.Name, p.IsBot,
            p.Placement > 0 ? p.Placement : match.Players.Count, UnitDto.Board(p.State.Board), Array.Empty<string>())).ToList(),
            roomId, ranked, match.Round);

    /// <summary>Ghi kết quả ván (mọi chế độ); tính rank nếu ranked. "TopTwo" đếm số lần vào nửa trên bảng (SAP: top 2, TFT: top 4).</summary>
    public Dictionary<string, RatingChange> RecordMatch(IReadOnlyList<SeatResult> seats, string roomId, bool ranked, int rounds)
    {
        var changes = new Dictionary<string, RatingChange>();
        lock (_sync)
        {
            var before = seats.Select(s => s.IsBot ? Rating.Bot : RatingOfUnlocked(s.ProfileId)).ToArray();
            var placements = seats.Select(s => s.Placement).ToArray();
            var after = ranked ? Rating.Update(before, placements) : before;
            int topHalf = Math.Max(1, seats.Count / 2);

            var record = new MatchRecord { RoomId = roomId, IsPrivate = !ranked, FinishedUtc = DateTime.UtcNow, Rounds = rounds };
            for (int i = 0; i < seats.Count; i++)
            {
                var p = seats[i];
                string pid = p.IsBot ? "" : p.ProfileId ?? "";
                record.Players.Add(new MatchRecordPlayer
                {
                    ProfileId = pid, Name = p.Name, IsBot = p.IsBot, Placement = placements[i],
                    RatingBefore = before[i], RatingAfter = after[i], Board = p.Board, Champions = p.Champions,
                });
                if (string.IsNullOrEmpty(pid)) continue;
                if (!_profiles.TryGetValue(pid, out var prof)) _profiles[pid] = prof = new ProfileRecord { Id = pid };
                prof.Name = p.Name;
                prof.Games++;
                if (placements[i] == 1) prof.Firsts++;
                if (placements[i] <= topHalf) prof.TopTwo++;
                prof.Rating = after[i];
                prof.LastPlayedUtc = record.FinishedUtc;
                changes[p.PlayerId] = new RatingChange(before[i], after[i]);
            }
            record.Players.Sort((a, b) => a.Placement.CompareTo(b.Placement));
            _history.Add(record);
            if (_history.Count > MaxHistory) _history.RemoveRange(0, _history.Count - MaxHistory);
            Save();
        }
        return changes;
    }

    public ProfileDto Profile(string profileId, string fallbackName, int recent = 10)
    {
        lock (_sync)
        {
            _profiles.TryGetValue(profileId ?? "", out var prof);
            int rating = prof?.Rating ?? Rating.Start;
            var dto = new ProfileDto
            {
                id = profileId ?? "",
                name = prof?.Name ?? fallbackName ?? "",
                rating = rating,
                tier = Rating.TierFor(rating).Id,
                rank = prof == null ? 0 : _profiles.Values.Count(o => o.Rating > rating) + 1,
                games = prof?.Games ?? 0,
                firsts = prof?.Firsts ?? 0,
                topTwo = prof?.TopTwo ?? 0,
            };
            if (prof != null)
            {
                var list = new List<MatchHistoryDto>();
                for (int i = _history.Count - 1; i >= 0 && list.Count < recent; i--)
                {
                    var rec = _history[i];
                    var me = rec.Players.FirstOrDefault(x => x.ProfileId == profileId);
                    if (me == null) continue;
                    list.Add(new MatchHistoryDto
                    {
                        finishedUtc = rec.FinishedUtc.ToString("o"),
                        rounds = rec.Rounds,
                        placement = me.Placement,
                        ratingBefore = me.RatingBefore,
                        ratingAfter = me.RatingAfter,
                        standings = rec.Players.Select(x => x.Name).ToArray(),
                        board = me.Board ?? Array.Empty<UnitDto>(),
                        champions = me.Champions ?? Array.Empty<string>(),
                    });
                }
                dto.recent = list.ToArray();
            }
            return dto;
        }
    }

    public LeaderboardEntryDto[] Leaderboard(int top = 20)
    {
        lock (_sync)
        {
            var sorted = _profiles.Values.Where(p => p.Games > 0)
                .OrderByDescending(p => p.Rating).ThenByDescending(p => p.Firsts).ThenBy(p => p.Name, StringComparer.Ordinal)
                .Take(Math.Clamp(top, 1, 100)).ToList();
            var result = new LeaderboardEntryDto[sorted.Count];
            for (int i = 0; i < sorted.Count; i++)
            {
                var p = sorted[i];
                result[i] = new LeaderboardEntryDto
                {
                    rank = i + 1, id = p.Id, name = p.Name, rating = p.Rating,
                    tier = Rating.TierFor(p.Rating).Id, games = p.Games, firsts = p.Firsts,
                };
            }
            return result;
        }
    }

    public MatchRecord[] History(int limit)
    {
        lock (_sync) return _history.AsEnumerable().Reverse().Take(Math.Clamp(limit, 1, 200)).ToArray();
    }

    private int RatingOfUnlocked(string pid) =>
        !string.IsNullOrEmpty(pid) && _profiles.TryGetValue(pid, out var p) ? p.Rating : Rating.Start;

    private string ProfilesPath => Path.Combine(_dir, "profiles.json");
    private string HistoryPath => Path.Combine(_dir, "history.json");

    private void Load()
    {
        try
        {
            if (File.Exists(ProfilesPath))
                foreach (var p in JsonSerializer.Deserialize<List<ProfileRecord>>(File.ReadAllText(ProfilesPath), Json) ?? new())
                    if (!string.IsNullOrEmpty(p.Id)) _profiles[p.Id] = p;
            if (File.Exists(HistoryPath))
                _history.AddRange(JsonSerializer.Deserialize<List<MatchRecord>>(File.ReadAllText(HistoryPath), Json) ?? new());
            _log.LogInformation("Profiles: {Count} loaded, {History} matches in history ({Dir})", _profiles.Count, _history.Count, _dir);
        }
        catch (Exception e)
        {
            _log.LogError(e, "Không đọc được dữ liệu rank ở {Dir} – bắt đầu trống", _dir);
        }
    }

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(_dir);
            WriteAtomic(ProfilesPath, JsonSerializer.Serialize(_profiles.Values.ToList(), Json));
            WriteAtomic(HistoryPath, JsonSerializer.Serialize(_history, Json));
        }
        catch (Exception e)
        {
            _log.LogError(e, "Không ghi được dữ liệu rank ở {Dir}", _dir);
        }
    }

    private static void WriteAtomic(string path, string content)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, content);
        File.Move(tmp, path, true);
    }
}
