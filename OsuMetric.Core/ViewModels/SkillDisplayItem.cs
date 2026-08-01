namespace OsuMetric.Core.ViewModels;

/// <summary>Один скилл в списке Skill Analysis: имя, значение 0..1, уровень (Strong/Average/Weak)</summary>
public class SkillDisplayItem
{
    public required string Name { get; init; }
    public required double Value { get; init; }
    public required string Level { get; init; }
}
