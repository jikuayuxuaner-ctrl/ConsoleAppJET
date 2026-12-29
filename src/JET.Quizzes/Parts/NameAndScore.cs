using JET.Papers.Parts;

namespace JET.Quizzes.Parts;

public sealed record NameAndScore(int Points) : Component
{
    public override Part Build() => new Text($"名前：＿＿＿＿＿＿＿＿＿＿＿＿　　点数：＿＿＿＿ / {Points}");
}
