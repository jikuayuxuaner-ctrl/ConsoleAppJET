using QuestPDF.Infrastructure;

namespace JET.Formats.Pdf;

// 縦に積むときの 1 かたまり
internal sealed record Block(Action<IContainer> Draw)
{
    // 何も描かず、場所だけを取る
    public static Block Empty { get; } = new(_ => { });

    // 次のかたまりと、別の紙に分かれないようにする
    public bool KeepWithNext { get; init; }

    public bool MaySplit { get; init; } = true;
}
