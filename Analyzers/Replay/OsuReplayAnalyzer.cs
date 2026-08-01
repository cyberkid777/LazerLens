using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Scoring;
using OsuLazerExporter.Models;
using osuTK;

namespace OsuLazerExporter.Analyzers.Replay;

/// <summary>
/// Строит ReplayAnalysis для osu!std из результата headless-симуляции: реальная стабильность
/// прицела (по HitEvent.Position относительно центра объекта) и упрощённая классификация
/// паттернов Flow/WideAngle по углу входа в объект.
///
/// Классификация паттерна — приближение (не копия внутренней логики OsuDifficultyCalculator):
/// угол между вектором (пред.объект → текущий) и (текущий → след.) больше ~100° — WideAngle,
/// меньше ~60° — Flow, иначе Neutral.
/// </summary>
public static class OsuReplayAnalyzer
{
    private const double WideAngleThresholdDeg = 100.0;
    private const double FlowAngleThresholdDeg = 60.0;

    /// <summary>
    /// Радиус объекта в osu!px по CS. Формула из лазера: r = 54.4 - 4.48 * cs.
    /// Нормализуем displacement относительно реального радиуса — иначе CS4 и CS7
    /// получают одинаковый штраф за разный по смыслу промах.
    /// </summary>
    private static double ObjectRadius(double cs) => 54.4 - 4.48 * cs;

    public static ReplayAnalysis Analyze(SimulationResult sim, double cs = 4.0)
    {
        var positioned = sim.HitEvents
            .Where(e => e.HitObject is IHasPosition)
            .Select(e => new
            {
                Event = e,
                Position = ((IHasPosition)e.HitObject).Position,
                e.HitObject.StartTime,
            })
            .OrderBy(x => x.StartTime)
            .ToList();

        double objectRadius = ObjectRadius(cs);

        var displacements = new List<double>();
        var flowDisplacements = new List<double>();
        var wideDisplacements = new List<double>();
        var missesByPattern = new Dictionary<string, int>();

        for (int i = 0; i < positioned.Count; i++)
        {
            var current = positioned[i];

            string pattern = "Neutral";
            if (i > 0 && i < positioned.Count - 1)
            {
                var prev = positioned[i - 1];
                var next = positioned[i + 1];

                Vector2 inVector = current.Position - prev.Position;
                Vector2 outVector = next.Position - current.Position;

                if (inVector.LengthSquared > 0 && outVector.LengthSquared > 0)
                {
                    double angle = AngleBetweenDeg(inVector, outVector);
                    pattern = angle >= WideAngleThresholdDeg ? "WideAngle"
                            : angle <= FlowAngleThresholdDeg ? "Flow"
                            : "Neutral";
                }
            }

            if (current.Event.Result.IsMiss())
            {
                missesByPattern[pattern] = missesByPattern.GetValueOrDefault(pattern) + 1;
                continue;
            }

            if (current.Event.Position is not { } clickPosition)
                continue;

            double displacement = Vector2.Distance(clickPosition, current.Position);
            displacements.Add(displacement);

            switch (pattern)
            {
                case "Flow":
                    flowDisplacements.Add(displacement);
                    break;
                case "WideAngle":
                    wideDisplacements.Add(displacement);
                    break;
            }
        }

        return new ReplayAnalysis
        {
            Available = true,
            DataSource = "Simulated",
            AimConsistency = DisplacementsToAccuracy(displacements, objectRadius),
            FlowAimAccuracy = flowDisplacements.Count > 0 ? DisplacementsToAccuracy(flowDisplacements, objectRadius) : null,
            WideAngleAimAccuracy = wideDisplacements.Count > 0 ? DisplacementsToAccuracy(wideDisplacements, objectRadius) : null,
            MissesByPattern = missesByPattern,
        };
    }

    private static double AngleBetweenDeg(Vector2 a, Vector2 b)
    {
        double dot = Vector2.Dot(a, b);
        double cos = dot / (a.Length * b.Length);
        cos = Math.Clamp(cos, -1.0, 1.0);
        return Math.Acos(cos) * 180.0 / Math.PI;
    }

    private static double? DisplacementsToAccuracy(List<double> displacements, double objectRadius)
    {
        if (displacements.Count == 0)
            return null;

        // Нормализуем на радиус объекта: displacement == radius → accuracy 0.5,
        // displacement == 0 → accuracy 1.0, displacement >= 2*radius → accuracy 0.0
        double meanDisplacement = displacements.Average();
        return Math.Clamp(1.0 - meanDisplacement / (objectRadius * 2.0), 0.0, 1.0);
    }
}
