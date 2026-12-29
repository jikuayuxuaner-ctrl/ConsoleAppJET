namespace JET.Papers.Parts;

// 部品を上から順に並べる
public sealed record Column(params IReadOnlyList<Part> Children) : Part;
