using JET.Papers;
using JET.Papers.Rendering;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JET.Formats.Pdf;

// 用紙を PDF の文書に組み立てる。ファイルにするか、画面に出すかは知らない
internal sealed class PdfDocument(StyleSheet<PdfStyle> styles)
{
    private const string FontFamily = "Noto Sans JP";
    private const float Margin = 36;

    // 見出しの下に、続きが少なくとも数行は入る高さ
    private const float RoomForStart = 100;

    private readonly PdfPartRenderer renderer = new(styles);

    static PdfDocument()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        foreach (string weight in new[] { "Regular", "Bold" })
            FontManager.RegisterFontFromEmbeddedResource(typeof(PdfDocument).Assembly, $"Fonts.NotoSansJP-{weight}.otf");
    }

    public IDocument Compose(Paper paper) =>
        Document.Create(document =>
        {
            foreach (var page in paper.Pages)
                document.Page(descriptor => Compose(descriptor, page));
        });

    private void Compose(PageDescriptor descriptor, Page page)
    {
        descriptor.Size(PageSizes.A4);
        descriptor.Margin(Margin);
        descriptor.DefaultTextStyle(style => style.FontFamily(FontFamily));

        descriptor.Content().Column(column => Stack(column, renderer.RenderContent(page)));

        if (renderer.RenderFooter(page) is { } footer)
            descriptor.Footer().Column(column => Stack(column, footer));
    }

    // 上から順に積む。次と離さないかたまりは、次のかたまりが来るまでためて、まとめて置く
    private static void Stack(ColumnDescriptor column, IReadOnlyList<Block> blocks)
    {
        var together = new List<Block>();

        foreach (var block in blocks)
        {
            together.Add(block);

            if (block.KeepWithNext)
                continue;

            Place(column.Item(), [.. together]);
            together.Clear();
        }

        if (together.Count > 0)
            Place(column.Item(), together);
    }

    // 1 組を置く。切ってはいけないものがあれば丸ごと、なければ続きが数行入る所から始める
    private static void Place(IContainer container, IReadOnlyList<Block> together)
    {
        if (together.Any(block => !block.MaySplit))
            container = container.PreventPageBreak();
        else if (together.Count > 1)
            container = container.EnsureSpace(RoomForStart);

        container.Column(column =>
        {
            foreach (var block in together)
                block.Draw(column.Item());
        });
    }
}
