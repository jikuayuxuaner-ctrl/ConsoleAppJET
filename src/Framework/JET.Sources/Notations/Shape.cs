namespace JET.Sources.Notations;

// 文章の形。自分の読み方を知っていて、入れ子に組み合わせられる
public abstract record Shape
{
    // この形で特別な意味を持つ印。ただの文字としては読まない
    internal abstract IEnumerable<string> Marks { get; }

    // 今いる場所から、この形として読み始められるか
    internal virtual bool Begins(Cursor cursor) => true;

    internal abstract Line Read(Cursor cursor);
}
