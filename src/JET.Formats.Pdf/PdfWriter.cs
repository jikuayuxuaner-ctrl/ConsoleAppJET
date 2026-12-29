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

    // 見出しの下に、続きが少なくとも数行は入る高さ
    private const float RoomForStart = 100;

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
        foreach (var together in GroupKept(blocks))
            Place(column.Item(), together);
    }

    // 次と離さないかたまりを、その次のかたまりと同じ組にまとめる
    private static IReadOnlyList<IReadOnlyList<Block>> GroupKept(IReadOnlyList<Block> blocks)
    {
        if (blocks.Count == 0)
            return [];

        int count = blocks.TakeWhile(block => block.KeepWithNext).Count() + 1;

        return [[.. blocks.Take(count)], .. GroupKept([.. blocks.Skip(count)])];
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
