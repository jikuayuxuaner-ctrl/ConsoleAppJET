namespace JET.Sources.Notations;

// 文章のどこを読んでいるか。印は、待っている形だけが読める
internal sealed class Cursor
{
    private readonly string text;
    private readonly IReadOnlyList<string> marks;
    private int at;

    public Cursor(string text, IReadOnlyList<string> marks)
    {
        // 空の印は、進まないまま何度でも読めてしまう
        if (marks.Contains(""))
            throw new ArgumentException("印を空にはできません", nameof(marks));

        this.text = text;
        this.marks = marks;
    }

    public bool AtEnd
    {
        get
        {
            SkipSpaces();
            return at >= text.Length;
        }
    }

    private bool AtMark => marks.Any(IsHere);

    public bool Sees(string mark)
    {
        SkipSpaces();
        return IsHere(mark);
    }

    public bool Take(string mark)
    {
        if (!Sees(mark))
            return false;

        at += mark.Length;
        return true;
    }

    public void Expect(string mark)
    {
        if (!Take(mark))
            throw Unreadable($"「{mark}」がありません");
    }

    // 次の印の手前までを読む
    public string TakeText()
    {
        var start = at;
        while (at < text.Length && !AtMark)
            at++;

        return text[start..at].Trim();
    }

    // 読み進めずに、次の印の手前までを見る
    public string PeekText()
    {
        var start = at;
        var found = TakeText();
        at = start;

        return found;
    }

    public FormatException Unexpected() => Unreadable(
        marks.FirstOrDefault(Sees) is { } mark
            ? $"「{mark}」は、ここには置けません"
            : $"「{PeekText()}」の前に、印がありません");

    public FormatException Unreadable(string reason) =>
        new($"{text.AsSpan(0, at).Count('\n') + 1} 行目: {reason}");

    private bool IsHere(string mark) => string.CompareOrdinal(text, at, mark, 0, mark.Length) == 0;

    // タブのように、空白が印を兼ねていることがある
    private void SkipSpaces()
    {
        while (at < text.Length && char.IsWhiteSpace(text[at]) && !AtMark)
            at++;
    }
}
