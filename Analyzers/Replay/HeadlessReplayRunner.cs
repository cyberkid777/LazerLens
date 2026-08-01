using osu.Game.Beatmaps;
using osu.Game.Scoring;
using osu.Game.Tests;
using osu.Game.Tests.Visual;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// Держит один headless GameHost на весь процесс и прогоняет через него реплеи один за другим,
/// используя ReplaySimulationScene + настоящий ScoreProcessor лазера.
/// </summary>
public static class HeadlessReplayRunner
{
    // Периодически пересоздаём host, чтобы не копить память за сотни симуляций подряд
    private const int MaxSimulationsPerHost = 50;

    private static CleanRunHeadlessGameHost? host;
    private static OsuTestScene.OsuTestSceneTestRunner? runner;
    private static int simulationsSinceHostStart;

    /// <summary>
    /// <paramref name="sourceBeatmap"/> — уже загруженная карта (например, из BeatmapParser.Load).
    /// Берём из неё только "сырой" IBeatmap — сама FlatWorkingBeatmap непригодна для геймплея
    /// (не реализует Track/Skin), настоящую WorkingBeatmap для Player строит ReplaySimulationScene.
    /// </summary>
    public static SimulationResult? Simulate(Score score, IWorkingBeatmap sourceBeatmap)
    {
        try
        {
            EnsureHost();

            var scene = new ReplaySimulationScene();
            scene.QueueReplay(score, sourceBeatmap.Beatmap);
            runner!.RunTestBlocking(scene);

            simulationsSinceHostStart++;
            return scene.BuildResult();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[HeadlessReplayRunner] Симуляция реплея не удалась: {ex}");
            return null;
        }
    }

    private static void EnsureHost()
    {
        if (host != null && simulationsSinceHostStart >= MaxSimulationsPerHost)
        {
            ShutDown();
        }

        if (host != null)
            return;

        var newHost = new CleanRunHeadlessGameHost(realtime: false);
        var newRunner = new OsuTestScene.OsuTestSceneTestRunner();

        var hostThread = new Thread(() => newHost.Run(newRunner))
        {
            IsBackground = true,
            Name = "HeadlessReplayRunner GameHost",
        };
        hostThread.Start();

        while (!newRunner.IsLoaded)
            Thread.Sleep(10);

        host = newHost;
        runner = newRunner;
        simulationsSinceHostStart = 0;
    }

    public static void ShutDown()
    {
        try
        {
            host?.Exit();
            host?.Dispose();
        }
        catch
        {
            // ignore — best-effort cleanup
        }
        finally
        {
            host = null;
            runner = null;
            simulationsSinceHostStart = 0;
        }
    }
}
