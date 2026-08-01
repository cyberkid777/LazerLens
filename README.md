# Lazer Lens

**Very early alpha. Many metrics are approximate and not yet calibrated against real data. Expect inaccuracies, especially in skillset values.**

A local skill analyzer for **osu!lazer** that reads your entire local score database — not just top 200 plays — and builds a detailed skillset profile for **osu!standard** and **osu!mania 4K**.

---

## What it does

### Score export
Reads `client.realm` directly from your osu!lazer installation and exports all scores to `scores.json`. No API calls, no login required — fully offline.

Exported per score:
- Full statistics (perfect / great / good / ok / meh / miss / combo_break / ignore_hit etc.)
- `MaxComboHit` — what you actually hit
- `MaxComboPossible` — theoretical max from `MaximumStatistics`
- `ComboEfficiency` — ratio of the two
- `TotalNotesHit` — sum of all hit judgements excluding LN ticks
- Mods, ruleset, date, rank, PP, beatmap metadata


### Skillset analysis (per score)
Every score is analyzed in two independent stages:

**Stage 1 — `MapSkillVector`** (what the map requires, independent of the player)
- osu!std: uses the real `OsuDifficultyCalculator` from the lazer source, maps official attributes (`AimDifficulty`, `SpeedDifficulty`, `ReadingDifficulty`, `SliderFactor`, `AimTopWeightedSliderFactor`, strain counts etc.) into skills
- mania 4K: parses the `.osu` file directly — jack intervals per column, chord/NPS density, LN ratio and hold length, SV complexity, trill detection, snap diversity for technical score

**Stage 2 — `PerformanceVector`** (how the player performed)
- Accuracy, perfect/great rate, combo efficiency, miss penalty, LN hold quality

**Final:** `MapSkill × PerformanceMultiplier → SkillProfile`

Mod adjustments are applied to `MapSkillVector` before the final multiply — DT stream map is treated as a different skillset than NM.

### osu!standard skills
`FlowAim` · `WideAngleAim` · `Precision` · `AimStamina` · `Speed` · `TappingStamina` · `FingerControl` · `DensityReading` · `SliderControl` · `Accuracy`

### osu!mania 4K skills
`Stream` · `Chordstream` · `JackSpeed` · `Chordjack` · `Stamina` · `Density` · `LnControl` · `Technical` · `TrillCoordination` · `SvReading`

### Player profile (`player_profile.json`)
Aggregates all scores into a persistent profile with:
- **Separate profiles for mania and osu!std** — skills are never mixed
- **Four time windows per ruleset:** AllTime / LastYear / Last30Days / Last7Days
- **Temporal decay** — scores from 6 months ago weigh ~2× less than recent ones (half-life 180 days)
- **Confidence per skill** — grows with the number of scores on maps that require that skill (0 = no data, 1 = 50+ qualifying scores)
- **Skill levels:** Strong / Average / Weak relative to your own profile
- **PrimarySkill / WeakestSkill** per window (WeakestSkill only counted where confidence > 0.2)
- **Monthly skill timeline** — which skill dominated each calendar month

### Best-score-per-map filtering
Only the best score per beatmap (by accuracy, then score value) is used for the player profile. This prevents heavily replayed maps from skewing the profile.

### Replay analysis (optional, `--with-replays`)
Runs a headless simulation of each `.osr` file through the real lazer `ScoreProcessor`. Adds:
- **mania:** real UR (Unstable Rate), early/late bias, LN release UR, per-column accuracy, `ColCoordinationScore` (how evenly accurate your fingers are)
- **osu!std:** aim consistency (normalized by object radius from CS), flow vs wide-angle miss classification, miss pattern aggregation per time window
- Results refine `PerformanceVector` — LN hold quality uses real release UR instead of crude `ignore_hit/ignore_miss` ratio

> ⚠️ Replay simulation is slow (~4–6 sec per replay after warmup, ~15 sec cold). Run it selectively.

---



Performance multiplier weights (how much accuracy vs combo vs miss rate affect each skill) are hand-tuned and **not calibrated against ground truth**. BPM/NPS normalization thresholds for mania are approximations. The `Technical` score for mania uses snap diversity as a proxy which can be fooled by BPM changes. These will improve over time.

---

## Requirements

- **osu!lazer** installed (tested on schema version 51 / build 2025.912.0)
- **osu! lazer source** cloned to `../osu` relative to this repo (required at build time — the analyzer uses the real difficulty calculators and replay decoder)
- **.NET 9 SDK**
- Windows (lazer's default data path is `%appdata%\osu`)

### Clone lazer source
```
git clone https://github.com/ppy/osu ../osu
```

---

## Build & run

```bash
# Console exporter only
dotnet build OsuLazerExporter.csproj

# Run — exports scores.json, analysis.json, player_profile.json
dotnet run --project OsuLazerExporter.csproj

# With replay simulation (slow)
dotnet run --project OsuLazerExporter.csproj -- --with-replays

# Full solution (includes GUI)
dotnet build OsuMetric.sln
dotnet run --project OsuMetric.Desktop/OsuMetric.Desktop.csproj
```

Output files appear in the working directory:
| File | Contents |
|---|---|
| `scores.json` | All exported scores with beatmap metadata |
| `analysis.json` | Per-score skill breakdown (MapSkillVector + PerformanceVector + Skills) |
| `player_profile.json` | Aggregated player profile — mania and osu separated, four time windows each |

---


## Supported rulesets

| Ruleset | Status |
|---|---|
| osu!mania 4K | ✅ Full analysis |
| osu!standard | ✅ Full analysis |
| osu!mania 7K+ | ❌  Not planned |
| osu!taiko | ❌ Not planned |
| osu!catch | ❌ Not planned |
