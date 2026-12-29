namespace JET.Sources.Notations;

// 同じ形の繰り返し。一つひとつが 1 行になる
public record Each(string By, Shape Shape)
{
    internal virtual IEnumerable<string> Marks => [By, .. Shape.Marks];

    public Source Read(string text)
    {
        var cursor = new Cursor(Prepare(text), [.. Marks.Distinct()]);
        var lines = ReadLines(cursor);

        // 読み残しは、どの形も待っていなかったもの
        return cursor.AtEnd ? new(lines) : throw cursor.Unexpected();
    }

    // 何も書いていない行は、数えない
    internal IReadOnlyList<Line> ReadLines(Cursor cursor)
    {
        var lines = new List<Line>();
        do
        {
            if (cursor.AtEnd || cursor.Sees(By))
                continue;

            var line = ReadLine(cursor);
            if (line.Inside.Count > 0 || line.Texts.Any(text => text.Length > 0))
                lines.Add(line);
        }
        while (cursor.Take(By));

        return lines;
    }

    private protected virtual string Prepare(string text) => text;

    private protected virtual Line ReadLine(Cursor cursor) => Shape.Read(cursor);
}

// 改行までが 1 行
public sealed record EachLine(Shape Shape) : Each("\n", Shape);
