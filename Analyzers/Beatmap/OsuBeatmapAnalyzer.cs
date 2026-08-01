using osu.Game.Rulesets.Osu.Difficulty;
using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Beatmap;

/// <summary>
/// Этап 1 для osu!std: строит MapSkillVector из OsuDifficultyAttributes.
/// Attributes уже посчитаны OsuDifficultyCalculator — здесь только маппинг
/// официальных чисел в наши скиллы.
/// </summary>
public static class OsuBeatmapAnalyzer
{
    public static MapSkillVector Analyze(OsuDifficultyAttributes a, double od)
    {
        int total = a.HitCircleCount + a.SliderCount + a.SpinnerCount;

        // ── Нормализация difficulty значений ─────────────────────────────────
        // Значения подобраны по реальным топ-картам:
        // aim 7.0 ≈ самые сложные aim карты, speed 6.0 ≈ самые сложные speed
        double aimN   = Math.Min(1.0, a.AimDifficulty    / 7.0);
        double speedN = Math.Min(1.0, a.SpeedDifficulty   / 6.0);
        double readN  = Math.Min(1.0, a.ReadingDifficulty / 4.0);

        // ── Факторы из официальных атрибутов ────────────────────────────────

        // SliderFactor: 1.0 = карта из кружков, < 1.0 = слайдеры влияют на aim
        // Инвертируем: sliderInfluence высокий = много сложных слайдеров
        double sliderInfluence = 1.0 - a.SliderFactor;

        // AimTopWeightedSliderFactor: доля слайдеров в топ aim-страйнах
        // Высокое значение = flow aim: нужно плавно вести курсор вдоль слайдеров
        // Низкое значение = snap/wide aim: прыжки между кружками
        double flowFactor = Math.Min(1.0, a.AimTopWeightedSliderFactor);

        // SpeedTopWeightedSliderFactor: слайдеры в топ speed страйнах
        // Высокое = требуется быстрый finger control на слайдерах
        double fingerFactor = Math.Min(1.0, a.SpeedTopWeightedSliderFactor);

        // Strain counts: количество "пиковых" страйнов = карта требует выносливости
        // 200 сложных страйнов = очень stamina-интенсивная карта
        double aimStaminaFactor   = Math.Min(1.0, a.AimDifficultStrainCount   / 200.0);
        double speedStaminaFactor = Math.Min(1.0, a.SpeedDifficultStrainCount / 200.0);

        // Состав карты
        double circleFraction = total > 0 ? (double)a.HitCircleCount / total : 0;
        double sliderFraction = total > 0 ? (double)a.SliderCount    / total : 0;
        double speedNoteFrac  = total > 0
            ? Math.Min(1.0, (double)a.SpeedNoteCount / total)
            : 0;

        // Сложные слайдеры: доля от всех слайдеров
        double difficultSliderFrac = a.SliderCount > 0
            ? Math.Min(1.0, (double)a.AimDifficultSliderCount / a.SliderCount)
            : 0;

        // ── Маппинг в скиллы ─────────────────────────────────────────────────

        return new MapSkillVector
        {
            // Flow Aim: высокий aim + большинство сложных страйнов на слайдерах
            // Карты типа: Sotarks, Reform — плавные потоки по слайдерам
            FlowAim = Clamp(aimN * (0.35 + 0.65 * flowFactor)),

            // Wide Angle Aim: высокий aim + прыжки без слайдеров
            // Карты типа: Monstrata, старый Cookiezi — резкие большие jumps
            WideAngleAim = Clamp(aimN * (0.35 + 0.65 * (1.0 - flowFactor)) * (circleFraction + 0.1)),

            // Precision: много кружков + нет слайдерной защиты (slider = проще целиться)
            // Маленькие прыжки требуют точности; CS влияет через stars
            Precision = Clamp(aimN * circleFraction * (1.0 - sliderInfluence * 0.4)),

            // Aim Stamina: много пиковых aim страйнов подряд = нужна выносливость прицела
            AimStamina = Clamp(aimN * aimStaminaFactor),

            // Speed: скоростная сложность × доля скоростных объектов
            Speed = Clamp(speedN * (0.4 + 0.6 * speedNoteFrac)),

            // Tapping Stamina: много пиковых speed страйнов подряд
            TappingStamina = Clamp(speedN * speedStaminaFactor),

            // Finger Control: слайдеры доминируют в speed страйнах
            // Требует быстрых движений пальцев по слайдер-трекам
            FingerControl = Clamp(speedN * (0.2 + 0.8 * fingerFactor) * sliderFraction),

            // Density Reading: официальный reading difficulty лазера
            // Высокое = много перекрывающихся объектов / стеки / overlap
            DensityReading = Clamp(readN),

            // Slider Control: карта из сложных слайдеров требует точного следования
            SliderControl = Clamp(sliderInfluence * 0.4 + difficultSliderFrac * 0.6),

            // Accuracy: строгость окна попадания (OD)
            // OD 10 = 1.0, OD 5 = 0.5 — карта наказывает за неточность
            Accuracy = Clamp(od / 10.0),

            DataSource = "BeatmapFile",
        };
    }

    /// <summary>Fallback: строим из метаданных когда нет .osu файла</summary>
    public static MapSkillVector FromMetadata(double stars, double ar, double od, double bpm)
    {
        double starN = Math.Min(1.0, stars / 8.0);

        return new MapSkillVector
        {
            FlowAim        = starN * 0.6,
            WideAngleAim   = starN * 0.5,
            Precision      = Math.Min(1.0, od / 10.0),
            AimStamina     = starN,
            Speed          = Math.Min(1.0, bpm / 300.0),
            TappingStamina = starN * 0.5,
            FingerControl  = starN * 0.3,
            DensityReading = Math.Max(0, (9.5 - ar) / 3.0),
            SliderControl  = starN * 0.4,
            Accuracy       = Math.Min(1.0, od / 10.0),
            DataSource     = "Metadata",
        };
    }

    private static double Clamp(double v) => Math.Clamp(v, 0.0, 1.0);
}
