namespace JET.Sources.Notations;

// 字下げで入れ子になる行の並び。深くなれば開き、浅くなれば閉じる
public sealed record Outline(Shape Shape) : Each("\n", Shape)
{
    private Enclosed Deeper => new(Open: Indentation.Deeper, Close: Indentation.Shallower, Inside: this);

    internal override IEnumerable<string> Marks =>
        [.. base.Marks, Indentation.Deeper, Indentation.Shallower];

    private protected override string Prepare(string text) => Indentation.Mark(text);

    private protected override Line ReadLine(Cursor cursor)
    {
        var line = Shape.Read(cursor);

        return Deeper.Begins(cursor)
            ? line with { Inside = [.. line.Inside, .. Deeper.Read(cursor).Inside] }
            : line;
    }
}
