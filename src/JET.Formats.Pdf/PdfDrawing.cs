using JET.Papers.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Blocks = System.Collections.Generic.IReadOnlyList<JET.Formats.Pdf.Block>;

namespace JET.Formats.Pdf;

// 部品を「上から順のかたまり」として描く。
// 1 つにまとめないのは、横に並ぶ部品と下線の高さをそろえて置けるようにするため
internal sealed class PdfDrawing(StyleSheet<PdfStyle> styles) : PartDrawing<Blocks, PdfStyle>(styles)
{
    private const float LabelWidth = 20;
    private const float Gap = 22;

    // 空でも 1 行分の高さを残す
    protected override Blocks DrawText(string text) =>
        [new(container => container.Text(text.Length > 0 ? text : "　"))];

    protected override Blocks DrawLabeled(string label, Blocks body) =>
        [.. body.Select((block, index) => block with { Draw = Indent(index == 0 ? label : string.Empty, block.Draw) })];

    protected override Blocks DrawColumn(IReadOnlyList<Blocks> children) =>
        [.. children.SelectMany(blocks => blocks)];

    // 横に並ぶ組ごとに、1 かたまりにする
    protected override Blocks DrawGrid(int perRow, bool maySplit, IReadOnlyList<Blocks> children) =>
        [.. children.Chunk(perRow).Select(row => new Block(container => PlaceRow(container, row, perRow)) { MaySplit = maySplit })];

    // 上の余白は最初のかたまりに、下線と下の余白は最後のかたまりに付ける
    protected override Blocks Decorate(Blocks drawn, PdfStyle style) =>
    [
        .. drawn.Select((block, index) =>
        {
            bool isFirst = index == 0;
            bool isLast = index == drawn.Count - 1;

            return block with
            {
                Draw = container => block.Draw(Frame(container, style, isFirst, isLast).DefaultTextStyle(text => Write(text, style))),
                KeepWithNext = block.KeepWithNext || (isLast && style.KeepWithNext),
            };
        }),
    ];

    private static Action<IContainer> Indent(string label, Action<IContainer> draw) =>
        container => container.Row(row =>
        {
            row.ConstantItem(LabelWidth).Text(label);
            draw(row.RelativeItem());
        });

    // 高さの違う部品は、下をそろえて置く
    private static void PlaceRow(IContainer container, IReadOnlyList<Blocks> parts, int perRow) =>
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                for (int i = 0; i < perRow; i++)
                {
                    if (i > 0)
                        columns.ConstantColumn(Gap);
                    columns.RelativeColumn();
                }
            });

            int height = parts.Max(blocks => blocks.Count);

            for (int i = 0; i < parts.Count; i++)
            {
                int top = height - parts[i].Count;

                for (int j = 0; j < parts[i].Count; j++)
                    parts[i][j].Draw(table.Cell().Row((uint)(top + j + 1)).Column((uint)(i * 2 + 1)));
            }
        });

    private static IContainer Frame(IContainer container, PdfStyle style, bool isFirst, bool isLast)
    {
        if (isFirst)
            container = container.PaddingTop(style.Above);

        if (isLast)
            container = container.PaddingBottom(style.Below);

        if (isLast && style.Underline > 0)
            container = container.BorderBottom(style.Underline).BorderColor(style.UnderlineColor).PaddingBottom(style.UnderlineGap);

        return style.Align switch
        {
            Align.Center => container.AlignCenter(),
            Align.Right => container.AlignRight(),
            _ => container,
        };
    }

    private static TextStyle Write(TextStyle text, PdfStyle style)
    {
        if (style.FontSize is { } size)
            text = text.FontSize(size);

        if (style.Color is { } color)
            text = text.FontColor(color);

        return style.Bold switch
        {
            true => text.Bold(),
            false => text.NormalWeight(),
            null => text,
        };
    }
}
