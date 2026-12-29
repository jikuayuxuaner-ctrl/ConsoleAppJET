using JET.Sources;
using JET.Sources.Notations;

namespace JET.Formats.PlainText;

// 1 行に「apple,りんご」と書いた txt。字下げした行は、上の行の中に入る
public sealed class TxtReader : IReader
{
    private static readonly Outline Notation = new(new SplitBy(",", new Text()));

    public Source Read(Stream file) => Notation.Read(TextFile.Read(file));
}
