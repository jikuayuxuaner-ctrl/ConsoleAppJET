using JET.Papers.Parts;

namespace JET.Quizzes.Parts;

public sealed record QuizTitle(string Title) : Component
{
    public override Part Build() => new Text(Title);
}
