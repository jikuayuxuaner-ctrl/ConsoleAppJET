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

    // 文字を 1 かたまりにする。空でも 1 行分の高さを残すのは、記入欄の場所をなくさないため
    protected override Blocks DrawText(string text) =>
        [new(container => container.Text(text.Length > 0 ? text : "　"))];

    // 印は最初のかたまりにだけ付ける。残りも同じ幅だけ下げ、中身の頭をそろえる
    protected override Blocks DrawLabeled(string label, Blocks body)
    {
        var labels = Enumerable.Repeat(string.Empty, body.Count).Prepend(label);

        return [.. body.Zip(labels, (block, text) => block with { Draw = Indent(text, block.Draw) })];
    }

    // 中の部品のかたまりを、そのまま上から順につなぐ
    protected override Blocks DrawColumn(IReadOnlyList<Blocks> children) =>
        [.. children.SelectMany(blocks => blocks)];

    // 横に並ぶ組ごとに 1 かたまりにする。組の単位で、紙の分かれ目を決められるようにするため
    protected override Blocks DrawGrid(int perRow, bool maySplit, IReadOnlyList<Blocks> children) =>
        [.. children.Chunk(perRow).Select(row => new Block(container => PlaceSideBySide(container, row, perRow)) { MaySplit = maySplit })];

    // 部品全体に見た目を付ける。上の余白は最初のかたまりに、下線と下の余白は最後のかたまりに付ける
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

    // 左に印の幅を空けて描く
    private static Action<IContainer> Indent(string label, Action<IContainer> draw) =>
        container => container.Row(row =>
        {
            row.ConstantItem(LabelWidth).Text(label);
            draw(row.RelativeItem());
        });

    // 部品を横に並べる。同じ段のかたまりを 1 行に置くので、片方だけが折り返しても下線の高さがそろう
    private static void PlaceSideBySide(IContainer container, IReadOnlyList<Blocks> parts, int perRow) =>
        container.Column(column =>
        {
            foreach (var line in Lines(AlignBottoms(FillRow(parts, perRow))))
                PlaceLine(column.Item(), line);
        });

    // 最後の組で部品が足りなくても列の幅が変わらないよう、空の部品で埋める
    private static IReadOnlyList<Blocks> FillRow(IReadOnlyList<Blocks> parts, int perRow) =>
        [.. parts, .. Enumerable.Repeat<Blocks>([], perRow - parts.Count)];

    // 段数の少ない部品は上を空のかたまりで埋め、下をそろえる
    private static IReadOnlyList<Blocks> AlignBottoms(IReadOnlyList<Blocks> parts)
    {
        int height = parts.Max(blocks => blocks.Count);

        return [.. parts.Select<Blocks, Blocks>(blocks => [.. Enumerable.Repeat(Block.Empty, height - blocks.Count), .. blocks])];
    }

    // 部品ごとの並びを、同じ段どうしの並びに組み替える。段数はそろっている前提
    private static IEnumerable<Blocks> Lines(IReadOnlyList<Blocks> parts) =>
        Enumerable.Range(0, parts[0].Count).Select<int, Blocks>(level => [.. parts.Select(blocks => blocks[level])]);

    // 同じ段のかたまりを、同じ幅で左から順に置く
    private static void PlaceLine(IContainer container, Blocks line) =>
        container.Row(row =>
        {
            row.Spacing(Gap);

            foreach (var block in line)
                block.Draw(row.RelativeItem());
        });

    // 余白、下線、寄せ方を付けた入れ物を返す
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

    // 文字の見た目を付ける。決めていない項目は、外側の見た目のままにする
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
