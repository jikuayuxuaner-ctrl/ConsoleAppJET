namespace JET.Sources;

// 読み込んだもの。何が書いてあったかだけを持ち、元の形式も、何を意味するかも知らない
public sealed record Source(params IReadOnlyList<Line> Lines);

// 1 行。行の中に、さらに行が入ることがある
public sealed record Line(params IReadOnlyList<string> Texts)
{
    public IReadOnlyList<Line> Inside { get; init; } = [];
}
