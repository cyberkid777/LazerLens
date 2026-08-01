namespace OsuLazerExporter.Models;

/// <summary>
/// Скиллсет карты — постоянные значения, не зависят от игрока.
/// Отвечает на вопрос: "что требует эта карта?"
/// </summary>
public class MapSkillVector
{
    // ── osu!std ─────────────────────────────────────────────────────────────
    public double FlowAim        { get; set; }
    public double WideAngleAim   { get; set; }
    public double Precision      { get; set; }
    public double AimStamina     { get; set; }
    public double Speed          { get; set; }
    public double TappingStamina { get; set; }
    public double FingerControl  { get; set; }
    public double DensityReading { get; set; }
    public double SliderControl  { get; set; }
    public double Accuracy       { get; set; }

    // ── osu!mania ───────────────────────────────────────────────────────────
    public double Stream             { get; set; }
    public double Chordstream        { get; set; }
    public double JackSpeed          { get; set; }
    public double Chordjack          { get; set; }
    public double Stamina            { get; set; }
    public double Density            { get; set; }
    public double LnControl          { get; set; }
    public double Technical          { get; set; }
    public double TrillCoordination  { get; set; }
    public double SvReading          { get; set; }

    public string DataSource { get; set; } = "Metadata";

    /// <summary>Копия вектора — используется чтобы не мутировать оригинал при применении модов</summary>
    public MapSkillVector Clone() => (MapSkillVector)MemberwiseClone();

    /// <summary>Возвращает только ненулевые скиллы как словарь</summary>
    public Dictionary<string, double> ToDict(string ruleset) =>
        ruleset is "osu" ? new()
        {
            ["FlowAim"]        = FlowAim,
            ["WideAngleAim"]   = WideAngleAim,
            ["Precision"]      = Precision,
            ["AimStamina"]     = AimStamina,
            ["Speed"]          = Speed,
            ["TappingStamina"] = TappingStamina,
            ["FingerControl"]  = FingerControl,
            ["DensityReading"] = DensityReading,
            ["SliderControl"]  = SliderControl,
            ["Accuracy"]       = Accuracy,
        }
        : new()
        {
            ["Stream"]            = Stream,
            ["Chordstream"]       = Chordstream,
            ["JackSpeed"]         = JackSpeed,
            ["Chordjack"]         = Chordjack,
            ["Stamina"]           = Stamina,
            ["Density"]           = Density,
            ["LnControl"]         = LnControl,
            ["Technical"]         = Technical,
            ["TrillCoordination"] = TrillCoordination,
            ["SvReading"]         = SvReading,
        };
}
