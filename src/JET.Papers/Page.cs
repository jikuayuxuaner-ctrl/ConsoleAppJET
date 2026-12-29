using JET.Papers.Parts;

namespace JET.Papers;

// 新しい紙から始まるまとまり。長ければ、2 枚以上の紙にあふれる
public sealed record Page(string Name, Part Content)
{
    // あふれた紙にも、同じものが付く
    public Part? Footer { get; init; }

    // この型の部品は、場所と見た目だけを残して、中の文字を空にする
    public Type? Emptied { get; init; }
}
