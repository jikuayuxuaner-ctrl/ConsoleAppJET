namespace JET.Sources.Notations;

// 間に印がある並び。「a,b,c」
public sealed record SplitBy(string Mark, Shape Shape) : Shape
{
    internal override IEnumerable<string> Marks => [Mark, .. Shape.Marks];

    internal override Line Read(Cursor cursor)
    {
        var parts = new List<Line>();
        do
            parts.Add(Shape.Read(cursor));
        while (cursor.Take(Mark));

        return new([.. parts.SelectMany(part => part.Texts)])
        {
            Inside = [.. parts.SelectMany(part => part.Inside)],
        };
    }
}
