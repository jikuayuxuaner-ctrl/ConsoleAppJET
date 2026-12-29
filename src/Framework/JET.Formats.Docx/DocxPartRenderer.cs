using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;
using JET.Papers.Rendering;
using Elements = System.Collections.Generic.IReadOnlyList<DocumentFormat.OpenXml.OpenXmlElement>;

namespace JET.Formats.Docx;

// 部品を、Word の段落と表にする。
// できた段落はまだ文書に入れていないので、外側の部品が印や見た目を書き足していく
internal sealed class DocxPartRenderer(StyleSheet<DocxStyle> styles) : PartRenderer<Elements, DocxStyle>(styles)
{
    private const float LabelWidth = 20;
    private const float Gap = 12;

    // 表の幅を 100% としたときの、Word での数え方
    private const int FullWidth = 5000;

    // 空でも全角の空白を置くのは、記入欄の場所をなくさないため
    protected override Elements RenderText(string text) =>
        [new Paragraph(new ParagraphProperties(), new Run(new RunProperties(), Letters(text.Length > 0 ? text : "　")))];

    // 全部の段落を印の幅だけ下げ、最初の段落だけを左に戻して印を付ける
    protected override Elements RenderLabeled(string label, Elements body)
    {
        var paragraphs = body.SelectMany(Paragraphs).ToList();

        foreach (var paragraph in paragraphs)
            Indent(paragraph);

        if (paragraphs.Count > 0)
            PutLabel(paragraphs[0], label);

        return body;
    }

    // 表が続くと Word が 1 つにつなげてしまうので、間に段落をはさむ
    protected override Elements RenderColumn(IReadOnlyList<Elements> children)
    {
        var stacked = new List<OpenXmlElement>();

        foreach (var element in children.SelectMany(elements => elements))
        {
            if (element is Table && stacked.LastOrDefault() is Table)
                stacked.Add(Thin.Paragraph());

            stacked.Add(element);
        }

        return stacked;
    }

    protected override Elements RenderGrid(int perRow, bool maySplit, IReadOnlyList<Elements> children)
    {
        var rows = children.Chunk(perRow).SelectMany(parts => PlaceSideBySide(parts, perRow, maySplit)).ToList();

        return rows.Count > 0 ? [new Table([TableLook(), Columns(perRow), .. rows])] : [];
    }

    // 部品全体に見た目を付ける。文字の見た目は、内側で決まっていれば変えない
    protected override Elements Decorate(Elements rendered, DocxStyle style)
    {
        if (rendered.Count == 0)
            return rendered;

        foreach (var paragraph in rendered.SelectMany(Paragraphs))
            Write(paragraph, style);

        var framed = rendered.ToList();

        if (style.KeepWithNext)
            KeepWithNext(framed[^1]);

        // 余白と下線は、段落にしか付けられない。端が表なら、段落を足してそこに付ける
        if (style.Above > 0)
        {
            if (framed[0] is not Paragraph)
                framed.Insert(0, Thin.Paragraph());

            var spacing = Spacing((Paragraph)framed[0]);
            spacing.Before = Add(spacing.Before, style.Above);
        }

        if (style.Below > 0 || style.Underline > 0)
        {
            if (framed[^1] is not Paragraph)
                framed.Add(Thin.Paragraph());

            var last = (Paragraph)framed[^1];
            var spacing = Spacing(last);
            spacing.After = Add(spacing.After, style.Below);

            if (style.Underline > 0)
                last.ParagraphProperties!.ParagraphBorders ??= Underline(style);
        }

        return framed;
    }

    // 部品を、下をそろえて横に並べる。
    // 下から数えて同じ段を表の 1 行に置くので、片方だけが折り返しても下線の高さがそろう
    private static IEnumerable<TableRow> PlaceSideBySide(IReadOnlyList<Elements> parts, int perRow, bool maySplit)
    {
        var height = parts.Max(elements => elements.Count);

        for (var fromBottom = height; fromBottom > 0; fromBottom--)
        {
            var row = new TableRow();
            // 記入欄は、片方だけが折り返しても下線がそろうように下へ寄せる。
            // その上の段は、番号の高さがそろうように上へ寄せる
            var place = fromBottom == 1 && height > 1 ? TableVerticalAlignmentValues.Bottom : TableVerticalAlignmentValues.Top;

            if (!maySplit)
                row.Append(new TableRowProperties(new CantSplit()));

            for (var i = 0; i < perRow; i++)
                row.Append(Cell(i < parts.Count && fromBottom <= parts[i].Count ? parts[i][^fromBottom] : Thin.Paragraph(), perRow, place));

            // 1 組が何行にもなるときは、行どうしも離れないようにする
            if (!maySplit && fromBottom > 1)
                KeepWithNext(row);

            yield return row;
        }
    }

    private static TableCell Cell(OpenXmlElement content, int perRow, TableVerticalAlignmentValues place)
    {
        var cell = new TableCell(
            new TableCellProperties(
                new TableCellWidth { Width = $"{FullWidth / perRow}", Type = TableWidthUnitValues.Pct },
                new TableCellVerticalAlignment { Val = place }),
            content);

        // マスは、段落で終わらなければならない
        if (content is not Paragraph)
            cell.Append(Thin.Paragraph());

        return cell;
    }

    private static TableProperties TableLook() => new(
        new TableWidth { Width = $"{FullWidth}", Type = TableWidthUnitValues.Pct },
        new TableLayout { Type = TableLayoutValues.Fixed },
        new TableCellMarginDefault(
            new TableCellLeftMargin { Width = 0, Type = TableWidthValues.Dxa },
            new TableCellRightMargin { Width = (short)Twips(Gap), Type = TableWidthValues.Dxa }));

    private static TableGrid Columns(int perRow) =>
        new(Enumerable.Range(0, perRow).Select(_ => new GridColumn { Width = $"{10466 / perRow}" }));

    private static void Indent(Paragraph paragraph)
    {
        var indentation = paragraph.ParagraphProperties!.Indentation ??= new();
        indentation.Left = Add(indentation.Left, LabelWidth);

        foreach (var stop in paragraph.ParagraphProperties.Tabs?.Elements<TabStop>() ?? [])
            stop.Position = stop.Position! + Twips(LabelWidth);
    }

    // 印の後ろのタブで、中身の頭をそろえる
    private static void PutLabel(Paragraph paragraph, string label)
    {
        var properties = paragraph.ParagraphProperties!;
        properties.Indentation!.Hanging = Add(properties.Indentation.Hanging, LabelWidth);
        properties.Tabs ??= new();
        properties.Tabs.InsertAt(new TabStop { Val = TabStopValues.Left, Position = Twips(LabelWidth) }, 0);

        properties.InsertAfterSelf(new Run(new RunProperties(), new Text(label), new TabChar()));
    }

    private static void Write(Paragraph paragraph, DocxStyle style)
    {
        if (style.Align != Align.Left)
            paragraph.ParagraphProperties!.Justification ??= new() { Val = style.Align == Align.Center ? JustificationValues.Center : JustificationValues.Right };

        foreach (var look in paragraph.Elements<Run>().Select(run => run.RunProperties!))
        {
            // Word は、文字の大きさを半分の pt で数える
            if (style.FontSize is { } size)
                look.FontSize ??= new() { Val = $"{(int)MathF.Round(size * 2)}" };

            if (style.Color is { } color)
                look.Color ??= new() { Val = Hex(color) };

            if (style.Bold is { } bold)
                look.Bold ??= new() { Val = bold };
        }
    }

    // 同じ下線の段落が続くと、Word は最後の 1 本しか引かない。間にも引くように頼む
    private static ParagraphBorders Underline(DocxStyle style)
    {
        // Word は、線の太さを 1/8 pt で数える
        var (thickness, color) = ((uint)MathF.Round(style.Underline * 8), Hex(style.UnderlineColor));

        return new(
            new BottomBorder { Val = BorderValues.Single, Size = thickness, Color = color, Space = 0 },
            new BetweenBorder { Val = BorderValues.Single, Size = thickness, Color = color, Space = 0 });
    }

    private static void KeepWithNext(OpenXmlElement element)
    {
        foreach (var paragraph in Paragraphs(element))
            paragraph.ParagraphProperties!.KeepNext ??= new();
    }

    private static IEnumerable<Paragraph> Paragraphs(OpenXmlElement element) =>
        element is Paragraph paragraph ? [paragraph] : element.Descendants<Paragraph>();

    private static SpacingBetweenLines Spacing(Paragraph paragraph) =>
        paragraph.ParagraphProperties!.SpacingBetweenLines ??= new();

    private static Text Letters(string text) => new(text) { Space = SpaceProcessingModeValues.Preserve };

    private static string Hex(string color) => color.TrimStart('#');

    private static string Add(StringValue? twips, float points) =>
        $"{int.Parse(twips?.Value ?? "0") + Twips(points)}";

    // Word は、長さを 1/20 pt で数える
    private static int Twips(float points) => (int)MathF.Round(points * 20);
}
