using System.Text.Json;
using Newtonsoft.Json.Linq;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Scoring;
using Realms;
using OsuLazerExporter.Models;
using OsuLazerExporter.Analyzers;
using OsuLazerExporter.Analyzers.Beatmap;
using OsuLazerExporter.Analyzers.Skills;

// Точечный пересчёт одного скора с реплеем — отдельная короткая ветка для GUI
// (кнопка "Analyze Replay" в карточке скора запускает это как child-процесс,
// не трогая Realm вообще — только scores.json/analysis.json).
if (args.Length >= 2 && args[0] == "--analyze-replay")
    return AnalyzeReplayForScore(args[1]);

string osuPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "osu",
    "client.realm"
);

Console.WriteLine($"Realm: {osuPath}");

// SchemaVersion соответствует osu!lazer 2025.912.0
// При обновлении лазера может потребоваться увеличить
const ulong RealmSchemaVersion = 51;

var config = new RealmConfiguration(osuPath)
{
    SchemaVersion = RealmSchemaVersion
};

using var realm = Realm.GetInstance(config);

var scores = realm.All<ScoreInfo>().ToList();

Console.WriteLine($"Found scores: {scores.Count}");

// ── Фильтрация ──────────────────────────────────────────────────────────────
// Поддерживаемые рулсеты: только 4K mania и osu!std
// taiko, catch, 7K+ mania — не анализируем
var supportedRulesets = new HashSet<string> { "mania", "osu" };

var filteredScores = scores
    .Where(s =>
    {
        string ruleset = s.Ruleset?.ShortName ?? "";
        if (!supportedRulesets.Contains(ruleset)) return false;

        // Для mania — только 4K (CS == 4)
        if (ruleset == "mania")
        {
            int keys = (int)(s.BeatmapInfo?.Difficulty?.CircleSize ?? 0);
            if (keys != 4) return false;
        }

        return true;
    })
    .ToList();

Console.WriteLine($"After filter (4K mania + osu!std): {filteredScores.Count}");

// ── Best score per map ───────────────────────────────────────────────────────
// Берём только лучший скор на каждой карте (по accuracy, затем по score)
// чтобы не перекашивать профиль в сторону часто играемых карт.
// Ключ группировки включает рулсет: конверт-карты (один .osu хеш, разные рулсеты)
// не должны схлопываться в один скор — иначе один из рулсетов молча теряется.
var bestScores = filteredScores
    .GroupBy(s => (s.Ruleset?.ShortName ?? "", s.BeatmapInfo?.Hash ?? s.ID.ToString()))
    .Select(g => g
        .OrderByDescending(s => s.Accuracy)
        .ThenByDescending(s => s.TotalScore)
        .First())
    .ToList();

Console.WriteLine($"Best scores (one per map): {bestScores.Count}");


var exportedScores = bestScores.Select(score =>
{
    var beatmap = score.BeatmapInfo;

    // ScoreInfo.PP из Realm всегда null для локальных скоров — считаем сами через
    // официальные DifficultyCalculator/PerformanceCalculator (нужен .osu файл карты).
    var workingForPP = beatmap != null
        ? OsuLazerExporter.Analyzers.Beatmap.BeatmapParser.Load(beatmap.Hash)
        : null;
    double? calculatedPP = OsuLazerExporter.Analyzers.PPCalculator.Calculate(score, workingForPP);

    return new ExportScore
    {
        Id = score.ID,

        PlayerName = string.IsNullOrWhiteSpace(score.RealmUser?.Username) ? "Unknown" : score.RealmUser.Username,

        Score = score.TotalScore,

        ScoreWithoutMods = score.TotalScoreWithoutMods,

        Accuracy = score.Accuracy,

        Combo = score.Combo,

        MaxComboHit = score.MaxCombo,

        MaxComboPossible = CalcMaxComboPossible(score.MaximumStatisticsJson),

        PP = calculatedPP,

        Date = score.Date.UtcDateTime,

        Passed = score.Passed,

        Rank = score.Rank.ToString(),

        PlayedRuleset = score.Ruleset?.ShortName ?? "unknown",

        BeatmapRuleset =
            beatmap?.Ruleset?.ShortName ?? "unknown",


        OnlineId = beatmap?.OnlineID ?? 0,

        LegacyOnlineId = score.LegacyOnlineID,

        ClientVersion = score.ClientVersion ?? "",

        HasOnlineReplay = score.HasOnlineReplay,

        IsLegacyScore = score.IsLegacyScore,

        ReplayFileHash = score.Files
            .FirstOrDefault(f => f.Filename.EndsWith(".osr", StringComparison.OrdinalIgnoreCase))
            ?.File.Hash,


        Mods = ParseMods(score.ModsJson),

        Statistics = ParseJson(score.StatisticsJson),

        TotalNotesHit = ParseJson(score.StatisticsJson)
            .Where(kv => kv.Key != "ignore_hit" && kv.Key != "ignore_miss")
            .Sum(kv => kv.Value),


        Beatmap = beatmap == null
            ? new BeatmapExport()
            :
            new BeatmapExport
            {
                Hash = beatmap.Hash ?? "",

                Md5Hash = beatmap.MD5Hash ?? "",

                BackgroundFileHash = string.IsNullOrEmpty(beatmap.Metadata?.BackgroundFile)
                    ? null
                    : beatmap.BeatmapSet?.GetFile(beatmap.Metadata.BackgroundFile)?.File.Hash,

                Title =
                    beatmap.Metadata?.Title ?? "",

                Artist =
                    beatmap.Metadata?.Artist ?? "",

                Creator =
                    beatmap.Metadata?.Author?.Username ?? "",


                Difficulty =
                    beatmap.DifficultyName,


                BPM = beatmap.BPM,

                Stars = beatmap.StarRating,

                Length =
                    beatmap.Length / 1000.0,

                LengthFormatted = TimeSpan
                    .FromMilliseconds(beatmap.Length)
                    .ToString(beatmap.Length >= 3_600_000 ? @"h\:mm\:ss" : @"m\:ss"),


                Objects =
                    beatmap.TotalObjectCount,


                CS =
					beatmap.Difficulty?.CircleSize ?? 0,

				AR =
					beatmap.Difficulty?.ApproachRate ?? 0,

				OD =
					beatmap.Difficulty?.OverallDifficulty ?? 0,

				HP =
					beatmap.Difficulty?.DrainRate ?? 0,
					
				Status = beatmap.Status.ToString(),

                KeyCount = (int)(beatmap.Difficulty?.CircleSize ?? 0)
            }
    };

}).ToList();

// --with-replays: дополнительно прогоняет headless-симуляцию геймплея по локальным .osr
// и уточняет Performance/Skills её результатами (реальный UR, стабильность прицела и т.п.).
// Это на порядки медленнее обычного экспорта (секунды на реплей вместо миллисекунд), поэтому
// выключено по умолчанию — включается явно.
bool withReplays = args.Contains("--with-replays");

File.WriteAllText(
    "scores.json",
    JsonSerializer.Serialize(
        exportedScores,
        new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder =
                System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        })
);



Console.WriteLine();
Console.WriteLine(withReplays
    ? "Analysing skills (with replay simulation — this will take a while)..."
    : "Analysing skills...");

var analyses      = new List<ScoreAnalysis>();
var contributions = new List<ScoreSkillContribution>();

var skillsSw = System.Diagnostics.Stopwatch.StartNew();

for (int i = 0; i < exportedScores.Count; i++)
{
    var s = exportedScores[i];
    Console.Write($"\r  [{i + 1}/{exportedScores.Count}] {skillsSw.Elapsed:hh\\:mm\\:ss} {s.Beatmap.Title[..Math.Min(40, s.Beatmap.Title.Length)]}...");

    var skillProfile = SkillProfiler.Profile(s, useReplay: withReplays);

    analyses.Add(ScoreAnalyzer.Analyze(s, skillProfile));
    contributions.Add(SkillProfiler.Contribute(s, skillProfile));
}
Console.WriteLine();

if (withReplays)
    OsuLazerExporter.Analyzers.Replay.HeadlessReplayRunner.ShutDown();


File.WriteAllText(
    "analysis.json",
    JsonSerializer.Serialize(
        analyses,
        new JsonSerializerOptions
        {
            WriteIndented = true
        })
);

// ── PlayerProfile ───────────────────────────────────────────────────────
Console.WriteLine("Building player profile...");
var playerProfile = PlayerProfileBuilder.Build(contributions);
File.WriteAllText(
    "player_profile.json",
    JsonSerializer.Serialize(
        playerProfile,
        new JsonSerializerOptions
        {
            WriteIndented = true
        })
);

Console.WriteLine();
Console.WriteLine("Export finished!");
Console.WriteLine($"Scores: {exportedScores.Count} | Files: scores.json, analysis.json, player_profile.json");

return 0;



static Dictionary<string,int> ParseJson(string json)
{
    var result = new Dictionary<string,int>();

    if(string.IsNullOrWhiteSpace(json))
        return result;


    try
    {
        var obj = JObject.Parse(json);

        foreach(var p in obj.Properties())
        {
            if(p.Value.Type == JTokenType.Integer)
            {
                result[p.Name] =
                    p.Value.Value<int>();
            }
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[ParseJson] Ошибка парсинга Statistics JSON: {ex.Message}");
    }

    return result;
}



// Считаем теоретический MaxCombo из MaximumStatistics:
// суммируем только те хиты, которые дают комбо (исключаем бонусы и ignore)
static int? CalcMaxComboPossible(string json)
{
    if (string.IsNullOrWhiteSpace(json))
        return null;

    // Ключи, которые НЕ дают комбо
    var nonComboKeys = new HashSet<string>
    {
        "ignore_hit", "ignore_miss",
        "small_bonus", "large_bonus",
        "small_tick_miss", "large_tick_miss"
    };

    try
    {
        var obj = JObject.Parse(json);
        int total = 0;

        foreach (var p in obj.Properties())
        {
            if (!nonComboKeys.Contains(p.Name) && p.Value.Type == JTokenType.Integer)
                total += p.Value.Value<int>();
        }

        return total > 0 ? total : null;
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[CalcMaxComboPossible] Ошибка парсинга MaximumStatistics JSON: {ex.Message}");
        return null;
    }
}

static int AnalyzeReplayForScore(string scoreIdArg)
{
    if (!Guid.TryParse(scoreIdArg, out var scoreId))
    {
        Console.Error.WriteLine("ERROR:Invalid score id");
        return 1;
    }

    Console.WriteLine("STAGE:Loading score data");

    if (!File.Exists("scores.json"))
    {
        Console.Error.WriteLine("ERROR:scores.json not found — run a full export first");
        return 1;
    }

    var exportedScores = JsonSerializer.Deserialize<List<ExportScore>>(File.ReadAllText("scores.json"))
        ?? new List<ExportScore>();

    var score = exportedScores.FirstOrDefault(s => s.Id == scoreId);
    if (score == null)
    {
        Console.Error.WriteLine("ERROR:Score not found in scores.json");
        return 1;
    }

    if (score.ReplayFileHash == null)
    {
        Console.Error.WriteLine("ERROR:No local replay available for this score");
        return 1;
    }

    Console.WriteLine("STAGE:Starting simulation engine");

    SkillProfile skillProfile;
    try
    {
        skillProfile = SkillProfiler.Profile(score, useReplay: true);
    }
    finally
    {
        OsuLazerExporter.Analyzers.Replay.HeadlessReplayRunner.ShutDown();
    }

    if (skillProfile.Replay is not { Available: true })
    {
        Console.Error.WriteLine("ERROR:Replay simulation failed — see log above");
        return 1;
    }

    Console.WriteLine("STAGE:Saving results");

    var analysis = ScoreAnalyzer.Analyze(score, skillProfile);

    var analyses = File.Exists("analysis.json")
        ? JsonSerializer.Deserialize<List<ScoreAnalysis>>(File.ReadAllText("analysis.json")) ?? new()
        : new List<ScoreAnalysis>();

    analyses.RemoveAll(a => a.ScoreId == scoreId);
    analyses.Add(analysis);

    File.WriteAllText(
        "analysis.json",
        JsonSerializer.Serialize(analyses, new JsonSerializerOptions { WriteIndented = true }));

    Console.WriteLine("DONE");
    return 0;
}

static List<string> ParseMods(string json)
{
    if(string.IsNullOrWhiteSpace(json))
        return new();


    try
    {
        var array = JArray.Parse(json);

        return array
            .Select(x =>
                x["acronym"]?.ToString() ?? "")
            .Where(x =>
                !string.IsNullOrEmpty(x))
            .ToList();
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"[ParseMods] Ошибка парсинга Mods JSON: {ex.Message}");
        return new();
    }
}