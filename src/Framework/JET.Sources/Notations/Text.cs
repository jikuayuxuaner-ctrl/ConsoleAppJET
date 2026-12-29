namespace JET.Sources.Notations;

// 次の印までの文字。印がすぐに来れば、空の文字になる
public sealed record Text : Shape
{
    internal override IEnumerable<string> Marks => [];

    internal override Line Read(Cursor cursor) => new(cursor.TakeText());
}
