using JET.Papers.Parts;

namespace JET.Quizzes;

public sealed record QuizTitle(string Title) : Component
{
    public override Part Build() => new Text(Title);
}

public sealed record NameAndScore(int Points) : Component
{
    public override Part Build() => new Text($"名前：＿＿＿＿＿＿＿＿＿＿＿＿　　点数：＿＿＿＿ / {Points}");
}

// Page の番号なので、紙にあふれても変わらない
public sealed record PageNumber(string Number) : Component
{
    public override Part Build() => new Text(Number);
}
