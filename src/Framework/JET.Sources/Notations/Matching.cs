using System.Text.RegularExpressions;

namespace JET.Sources.Notations;

// 正規表現に、全体が合う文字。印を越えては読まないので、入れ子の形は崩れない。
// ( ) で囲んだところを返し、( ) がなければ全体を返す
public sealed record Matching(string Pattern) : Shape
{
    private readonly Regex regex = new($@"\A(?:{Pattern})\z");

    internal override IEnumerable<string> Marks => [];

    // OneOf の中では、合わなければ次の形に進む
    internal override bool Begins(Cursor cursor) => regex.IsMatch(cursor.PeekText());

    internal override Line Read(Cursor cursor)
    {
        if (!Begins(cursor))
            throw cursor.Unreadable($"「{cursor.PeekText()}」は、決めた形に合いません");

        var match = regex.Match(cursor.TakeText());

        return match.Groups.Count > 1
            ? new([.. match.Groups.Values.Skip(1).Select(group => group.Value.Trim())])
            : new(match.Value);
    }
}
