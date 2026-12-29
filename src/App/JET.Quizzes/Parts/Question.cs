using JET.Papers.Parts;

namespace JET.Quizzes.Parts;

// 問題文
public sealed record Question(string Value) : Component
{
    public override Part Build() => new Text(Value);
}
