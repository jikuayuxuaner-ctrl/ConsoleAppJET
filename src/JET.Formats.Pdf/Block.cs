using QuestPDF.Infrastructure;

namespace JET.Formats.Pdf;

// 縦に積むときの 1 かたまり
internal sealed record Block(Action<IContainer> Draw);
