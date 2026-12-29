namespace JET.Papers.Parts;

// 部品を左から右へ、PerRow 個ずつ並べる
public sealed record Grid(int PerRow, params IReadOnlyList<Part> Children) : Part
{
    // 横に並ぶ組が、2 枚の紙に分かれてもよいか
    public bool MaySplit { get; init; }
}
