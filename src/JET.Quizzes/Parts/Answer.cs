using JET.Papers.Parts;

namespace JET.Quizzes.Parts;

// 正解を書く欄。問題用紙では空になるので、正解は必ずこの部品で置く
public sealed record Answer(string Value) : Component
{
    public override Part Build() => new Text(Value);
}
