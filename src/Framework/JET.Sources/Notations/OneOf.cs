namespace JET.Sources.Notations;

// 上から順に見て、最初に読み始められる形で読む。Text は何でも読めるので、最後に置く
public sealed record OneOf(params IReadOnlyList<Shape> Shapes) : Shape
{
    internal override IEnumerable<string> Marks => Shapes.SelectMany(shape => shape.Marks);

    internal override bool Begins(Cursor cursor) => Shapes.Any(shape => shape.Begins(cursor));

    internal override Line Read(Cursor cursor) =>
        Shapes.FirstOrDefault(shape => shape.Begins(cursor)) is { } shape
            ? shape.Read(cursor)
            : throw cursor.Unreadable($"「{cursor.PeekText()}」は、どの形にも合いません");
}
