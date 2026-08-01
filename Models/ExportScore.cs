namespace OsuLazerExporter.Models;

public class ExportScore
{
    public Guid Id { get; set; }

    /// <summary>Локальный ник, под которым сыгран скор (score.RealmUser.Username) — на одном
    /// клиенте может быть несколько профилей/импортированных чужих реплеев</summary>
    public string PlayerName { get; set; } = "";

    public long Score { get; set; }

    public long ScoreWithoutMods { get; set; }

    public double Accuracy { get; set; }

    public int Combo { get; set; }

    /// <summary>Максимальный комбо набитый игроком в этомране</summary>
    public int MaxComboHit { get; set; }

    /// <summary>Максимально возможный комбо на карте (из MaximumStatistics)</summary>
    public int? MaxComboPossible { get; set; }

    public double? PP { get; set; }

    public DateTimeOffset Date { get; set; }

    public bool Passed { get; set; }

    public string Rank { get; set; } = "";

    public string PlayedRuleset { get; set; } = "";

    public string BeatmapRuleset { get; set; } = "";

    public long OnlineId { get; set; }

    public long LegacyOnlineId { get; set; }

    public string ClientVersion { get; set; } = "";

    public bool HasOnlineReplay { get; set; }

    public bool IsLegacyScore { get; set; }

    /// <summary>Хеш локального .osr файла (из ScoreInfo.Files), null если реплея нет локально</summary>
    public string? ReplayFileHash { get; set; }


    public List<string> Mods { get; set; } = new();

    public Dictionary<string, int> Statistics { get; set; } = new();

    // Сумма всех хитов (без ignore_hit), удобно для вычисления MissRate и прочего
    public int TotalNotesHit { get; set; }

    public BeatmapExport Beatmap { get; set; } = new();
}


public class BeatmapExport
{
    public string Hash { get; set; } = "";

    /// <summary>Legacy MD5-хеш карты (как в osu!stable) — используется внутри .osr файлов, отличается от Hash (content-store)</summary>
    public string Md5Hash { get; set; } = "";

    /// <summary>Content-store хеш файла фона (для OsuFileStore.GetFilePath), null если фона нет</summary>
    public string? BackgroundFileHash { get; set; }

    public long OnlineId { get; set; }

    public string Title { get; set; } = "";

    public string Artist { get; set; } = "";

    public string Creator { get; set; } = "";

    public string Difficulty { get; set; } = "";

    public double BPM { get; set; }

    public double Stars { get; set; }

    public double Length { get; set; }

    public string LengthFormatted { get; set; } = "";

    public int Objects { get; set; }

    public double CS { get; set; }

    public double AR { get; set; }

    public double OD { get; set; }

    public double HP { get; set; }

    public int? MaxCombo { get; set; }

    // Для mania: количество колонок (CS используется как KeyCount в лазере)
    public int KeyCount { get; set; }

    public string Status { get; set; } = "";
}