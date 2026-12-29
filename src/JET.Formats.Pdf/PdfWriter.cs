using JET.Papers;
using JET.Papers.Rendering;
using QuestPDF.Fluent;

namespace JET.Formats.Pdf;

public sealed class PdfWriter(StyleSheet<PdfStyle> styles) : IWriter
{
    private readonly PdfDocument document = new(styles);

    public void Write(Paper paper, Stream destination) =>
        document.Compose(paper).GeneratePdf(destination);
}
