using JET.Papers.Parts;

namespace JET.Quizzes.Parts;

public sealed record SectionHeading(string Heading) : Component
{
    public override Part Build() => new Text($"【{Heading}】");
}
