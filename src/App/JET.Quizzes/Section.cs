using JET.Papers.Parts;

namespace JET.Quizzes;

// 大問。並べた部品の一つひとつが、番号の付く設問になる
public sealed record Section(string Heading, int PerRow, params IReadOnlyList<Part> Problems) : Component
{
    // 前のページの続きなら、番号も続きから始める
    public int FirstNumber { get; init; } = 1;

    // 1 問が 2 枚の紙に分かれてもよいか
    public bool MaySplit { get; init; }

    public override Part Build() => new Column(
        new SectionHeading(Heading),
        new Grid(PerRow, [.. Problems.Select((problem, index) => new Labeled($"{FirstNumber + index}.", problem))])
        {
            MaySplit = MaySplit,
        });
}

public sealed record SectionHeading(string Heading) : Component
{
    public override Part Build() => new Text($"【{Heading}】");
}
