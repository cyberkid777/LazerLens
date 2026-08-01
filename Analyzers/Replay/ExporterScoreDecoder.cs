using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Osu;
using osu.Game.Scoring.Legacy;
using OsuLazerExporter.Analyzers.Beatmap;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// Реализация LegacyScoreDecoder для консольного экспортера: без RulesetStore/BeatmapManager.
/// .osr хранит legacy MD5-хеш карты (как в osu!stable), а не content-store хеш, которым
/// лазер адресует файлы на диске — поэтому карту резолвим не по хешу из файла напрямую,
/// а по паре (legacyMd5Hash, contentHash) того скора, для которого декодируем реплей:
/// legacyMd5Hash должен совпасть с тем, что лежит внутри .osr (иначе карта на диске уже другая версия).
/// </summary>
internal class ExporterScoreDecoder : LegacyScoreDecoder
{
    private readonly string expectedMd5Hash;
    private readonly string contentHash;

    public ExporterScoreDecoder(string expectedMd5Hash, string contentHash)
    {
        this.expectedMd5Hash = expectedMd5Hash;
        this.contentHash = contentHash;
    }

    protected override Ruleset GetRuleset(int rulesetId) => rulesetId switch
    {
        0 => new OsuRuleset(),
        3 => new ManiaRuleset(),
        _ => throw new NotSupportedException($"Ruleset {rulesetId} не поддерживается для анализа реплеев")
    };

    protected override WorkingBeatmap GetBeatmap(string md5Hash)
    {
        if (!string.Equals(md5Hash, expectedMd5Hash, StringComparison.OrdinalIgnoreCase))
            throw new BeatmapNotFoundException(md5Hash); // локальная карта — другая версия, чем та на которой играли

        var working = BeatmapParser.Load(contentHash) as WorkingBeatmap;
        return working ?? throw new BeatmapNotFoundException(md5Hash);
    }
}
