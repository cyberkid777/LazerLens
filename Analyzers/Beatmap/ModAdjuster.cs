using OsuLazerExporter.Models;

namespace OsuLazerExporter.Analyzers.Beatmap;

/// <summary>
/// Применяет эффект модов к MapSkillVector.
/// Моды меняют что требует карта — DT stream map это другой скиллсет чем NM.
///
/// Поддерживаемые моды:
/// DT/NC  — ускорение ×1.5: повышает Speed/Stream/Jack, снижает Stamina (карта короче)
/// HT     — замедление ×0.75: понижает Speed, повышает Stamina (карта длиннее)
/// HR     — повышает OD/AR/CS: повышает Precision/Accuracy, повышает DensityReading
/// EZ     — понижает OD/AR/CS: снижает Precision/Accuracy
/// HD     — скрывает объекты: повышает DensityReading
/// MR/FL  — mirror/flashlight: незначительный эффект, игнорируем
/// 4K     — конвертация из другого рулсета в 4K: учитываем как есть
/// </summary>
public static class ModAdjuster
{
    public static MapSkillVector Apply(MapSkillVector map, List<string> mods, string ruleset)
    {
        if (mods.Count == 0) return map;

        bool hasDt = mods.Contains("DT") || mods.Contains("NC");
        bool hasHt = mods.Contains("HT") || mods.Contains("DC");
        bool hasHr = mods.Contains("HR");
        bool hasEz = mods.Contains("EZ");
        bool hasHd = mods.Contains("HD");

        // Ни один из распознаваемых модов не встретился (например только служебные "4K"/"CL") —
        // нет смысла клонировать и помечать "+Mods", когда ничего реально не изменится.
        if (!hasDt && !hasHt && !hasHr && !hasEz && !hasHd)
            return map;

        // Клонируем чтобы не мутировать оригинал
        var m = map.Clone();

        // ── DT/NC: скорость ×1.5 ────────────────────────────────────────────
        if (hasDt)
        {
            if (ruleset == "mania")
            {
                // Stream/Jack BPM ×1.5 — значительно сложнее
                m.Stream            = Clamp(m.Stream            * 1.35);
                m.JackSpeed         = Clamp(m.JackSpeed         * 1.35);
                m.Chordstream       = Clamp(m.Chordstream       * 1.25);
                m.Chordjack         = Clamp(m.Chordjack         * 1.25);
                m.TrillCoordination = Clamp(m.TrillCoordination * 1.2);
                m.Density           = Clamp(m.Density           * 1.3);
                // Карта короче — меньше выносливости нужно
                m.Stamina           = Clamp(m.Stamina           * 0.75);
                // SV с DT читается иначе (скорость скролла ×1.5)
                m.SvReading         = Clamp(m.SvReading         * 1.2);
            }
            else // osu!std
            {
                // AR повышается до ~10.33+ — объекты появляются быстрее
                m.DensityReading    = Clamp(m.DensityReading    * 1.3);
                m.Speed             = Clamp(m.Speed             * 1.4);
                m.TappingStamina    = Clamp(m.TappingStamina    * 1.3);
                m.FlowAim           = Clamp(m.FlowAim           * 1.2);
                m.WideAngleAim      = Clamp(m.WideAngleAim      * 1.2);
                m.FingerControl     = Clamp(m.FingerControl      * 1.3);
                m.AimStamina        = Clamp(m.AimStamina        * 0.8);
            }
        }

        // ── HT: скорость ×0.75 ──────────────────────────────────────────────
        if (hasHt)
        {
            if (ruleset == "mania")
            {
                m.Stream            = Clamp(m.Stream            * 0.7);
                m.JackSpeed         = Clamp(m.JackSpeed         * 0.7);
                m.Chordstream       = Clamp(m.Chordstream       * 0.75);
                m.Chordjack         = Clamp(m.Chordjack         * 0.75);
                m.Density           = Clamp(m.Density           * 0.75);
                // Карта длиннее — больше stamina
                m.Stamina           = Clamp(m.Stamina           * 1.2);
            }
            else
            {
                m.Speed             = Clamp(m.Speed             * 0.65);
                m.TappingStamina    = Clamp(m.TappingStamina    * 0.7);
                m.FlowAim           = Clamp(m.FlowAim           * 0.85);
                m.WideAngleAim      = Clamp(m.WideAngleAim      * 0.85);
                m.AimStamina        = Clamp(m.AimStamina        * 1.15);
            }
        }

        // ── HR: OD+4, AR+4, CS+30% ──────────────────────────────────────────
        if (hasHr)
        {
            if (ruleset == "osu")
            {
                // CS больше = объекты меньше = нужна точность
                m.Precision         = Clamp(m.Precision         * 1.3);
                m.Accuracy          = Clamp(m.Accuracy          * 1.25);
                // AR выше = меньше времени на реакцию
                m.DensityReading    = Clamp(m.DensityReading    * 1.15);
                m.WideAngleAim      = Clamp(m.WideAngleAim      * 1.1);
            }
            else // mania HR: только OD повышается
            {
                m.Technical         = Clamp(m.Technical         * 1.05);
            }
        }

        // ── EZ: OD/2, AR/2, CS/2 ────────────────────────────────────────────
        if (hasEz)
        {
            if (ruleset == "osu")
            {
                m.Precision         = Clamp(m.Precision         * 0.7);
                m.Accuracy          = Clamp(m.Accuracy          * 0.75);
                m.DensityReading    = Clamp(m.DensityReading    * 0.85);
            }
        }

        // ── HD: скрывает объекты ─────────────────────────────────────────────
        if (hasHd)
        {
            if (ruleset == "osu")
            {
                // Нужно запомнить где появятся объекты — reading сложнее
                m.DensityReading    = Clamp(m.DensityReading    * 1.2);
                m.FlowAim           = Clamp(m.FlowAim           * 1.05);
            }
            else // mania HD: скрывает ноты снизу — SV/LN читать труднее
            {
                m.SvReading         = Clamp(m.SvReading         * 1.15);
                m.LnControl         = Clamp(m.LnControl         * 1.1);
            }
        }

        m.DataSource = map.DataSource + "+Mods";
        return m;
    }

    private static double Clamp(double v) => Math.Clamp(v, 0.0, 1.0);
}
