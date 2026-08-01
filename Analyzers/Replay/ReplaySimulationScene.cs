using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Judgements;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Tests.Beatmaps;
using osu.Game.Tests.Visual;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// TestScene, которая прогоняет один реплей через настоящий ReplayPlayer/ScoreProcessor лазера headless.
/// Один экземпляр рассчитан на один прогон (RunTestBlocking вызывается снаружи через HeadlessReplayRunner).
/// По образцу osu.Game\Tests\Visual\ReplayStabilityTestScene.cs.
///
/// Важно: ускоренный (non-realtime) игровой клок продвигается только пока активно выполняется
/// шаг очереди TestScene (AddStep/AddUntilStep) — вне очереди (например, если ждать снаружи через
/// Thread.Sleep-поллинг) геймплей не прогрессирует вовсе. При этом у AddUntilStep нет параметра
/// timeout — внутренний лимит фиксирован и мал (~10 сек), чего не хватает на длинную карту.
/// Поэтому ждём "до завершения" цепочкой шагов с таймаутом-эвристикой (heartbeat) — каждый шаг
/// переживает свой короткий внутренний таймаут, а сама цепочка суммарно покрывает произвольно
/// длинную карту. Гранулярность шага НЕ привязана к judgement'ам: чем крупнее шаг, тем меньше
/// служебных Drawable-степов создаётся (на плотных картах их были тысячи, что само по себе
/// доминировало по затратам CPU над самой симуляцией).
/// </summary>
[HeadlessTest]
public partial class ReplaySimulationScene : RateAdjustedBeatmapTestScene
{
    // (кол-во шагов) x ProgressHeartbeat = верхняя граница суммарного реального времени на реплей.
    private const int ProgressChunks = 60;
    private static readonly TimeSpan ProgressHeartbeat = TimeSpan.FromSeconds(1);

    [Resolved]
    private AudioManager audio { get; set; } = null!;

    private ReplayPlayer? currentPlayer;
    private readonly List<JudgementResult> judgements = new();
    private List<osu.Game.Rulesets.Scoring.HitEvent> capturedHitEvents = new();
    private DateTime lastProgressAt;

    public void QueueReplay(Score score, IBeatmap beatmap)
    {
        // Приглушаем звук — без этого BASS реально проигрывает хитсаунды/музыку на аудио-устройство.
        AddStep("mute audio", () =>
        {
            audio.VolumeSample.Value = 0;
            audio.VolumeTrack.Value = 0;
        });

        AddStep("set ruleset", () => Ruleset.Value = score.ScoreInfo.Ruleset);
        AddStep("set mods", () => SelectedMods.Value = score.ScoreInfo.Mods);
        AddStep("set beatmap", () => Beatmap.Value = new TestWorkingBeatmap(beatmap, audioManager: audio));
        AddStep("push player", () => pushNewPlayer(score));

        AddUntilStep("wait until player is loaded", () => currentPlayer!.IsCurrentScreen());

        for (int chunkIndex = 0; chunkIndex < ProgressChunks; chunkIndex++)
        {
            AddUntilStep("progress or completion", () =>
            {
                if (currentPlayer!.GameplayState.HasCompleted)
                    return true;

                if (DateTime.UtcNow - lastProgressAt <= ProgressHeartbeat)
                    return false;

                lastProgressAt = DateTime.UtcNow;
                return true;
            });
        }

        AddAssert("replay finished", () => currentPlayer!.GameplayState.HasCompleted);

        // Снимок HitEvents нужно брать ДО выхода с экрана: при выходе/переходе на результаты
        // ScoreProcessor может откатывать (Revert) часть judgement'ов, из-за чего HitEvents
        // к моменту фактического чтения (после RunTestBlocking) внезапно оказывается пустым.
        AddStep("capture hit events", () =>
            capturedHitEvents = currentPlayer!.GameplayState.ScoreProcessor.HitEvents.ToList());

        // По завершении карты Player сам пушит результаты сверху себя — Exit() на самом Player'е
        // упадёт с ScreenHasChildException, поэтому выходим циклом "текущий экран" сверху вниз,
        // как это делает ScreenTestScene.addExitAllScreensStep().
        AddUntilStep("exit all screens", () =>
        {
            if (Stack.CurrentScreen == null)
                return true;

            Stack.Exit();
            return false;
        });
    }

    public SimulationResult BuildResult() => new SimulationResult
    {
        Judgements = judgements.ToList(),
        HitEvents = capturedHitEvents,
    };

    private void pushNewPlayer(Score score)
    {
        lastProgressAt = DateTime.UtcNow;
        var player = new ReplayPlayer(score);
        player.OnLoadComplete += _ =>
        {
            player.GameplayState.ScoreProcessor.NewJudgement += result =>
            {
                if (currentPlayer == player)
                    judgements.Add(result);
            };
        };
        LoadScreen(currentPlayer = player);
    }
}
