using JET.Papers.Parts;

namespace JET.Quizzes.Parts;

// Page の番号なので、紙にあふれても変わらない
public sealed record PageNumber(string Number) : Component
{
    public override Part Build() => new Text(Number);
}
