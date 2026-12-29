using JET.Papers;
using JET.Papers.Drawing;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace JET.Formats.Pdf;

public sealed class PdfWriter(StyleSheet<PdfStyle> styles) : IWriter
{
    private const string FontFamily = "Noto Sans JP";
    private const float Margin = 36;

    private readonly PdfDrawing drawing = new(styles);

    static PdfWriter()
    {
        QuestPDF.Settings.License = LicenseType.Community;

        foreach (string weight in new[] { "Regular", "Bold" })
            FontManager.RegisterFontFromEmbeddedResource(typeof(PdfWriter).Assembly, $"Fonts.NotoSansJP-{weight}.otf");
    }

    public void Write(Paper paper, Stream destination) =>
        Document.Create(document =>
        {
            foreach (var page in paper.Pages)
                document.Page(descriptor => Compose(descriptor, page));
        }).GeneratePdf(destination);

    private void Compose(PageDescriptor descriptor, Page page)
    {
        descriptor.Size(PageSizes.A4);
        descriptor.Margin(Margin);
        descriptor.DefaultTextStyle(style => style.FontFamily(FontFamily));

        descriptor.Content().Column(column => Stack(column, drawing.DrawContent(page)));

        if (drawing.DrawFooter(page) is { } footer)
            descriptor.Footer().Column(column => Stack(column, footer));
    }

    // 上から順に積む
    private static void Stack(ColumnDescriptor column, IReadOnlyList<Block> blocks)
    {
        foreach (var block in blocks)
            block.Draw(column.Item());
    }
}
