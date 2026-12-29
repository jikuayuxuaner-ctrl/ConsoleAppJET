using QuestPDF.Infrastructure;

namespace JET.Formats.Pdf;

// 縦に積むときの 1 かたまり
internal sealed record Block(Action<IContainer> Draw)
{
    // 次のかたまりと、別の紙に分かれないようにする
    public bool KeepWithNext { get; init; }

    public bool MaySplit { get; init; } = true;
}
