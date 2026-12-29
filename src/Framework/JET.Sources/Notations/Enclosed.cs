namespace JET.Sources.Notations;

// 開く印と閉じる印で囲んだもの。中の行は、囲みを書いた行の中に入る。「[a,b]」
public sealed record Enclosed(string Open, string Close, Each Inside) : Shape
{
    internal override IEnumerable<string> Marks => [Open, Close, .. Inside.Marks];

    internal override bool Begins(Cursor cursor) => cursor.Sees(Open);

    internal override Line Read(Cursor cursor)
    {
        cursor.Expect(Open);
        var lines = cursor.Sees(Close) ? [] : Inside.ReadLines(cursor);
        cursor.Expect(Close);

        return new() { Inside = lines };
    }
}
