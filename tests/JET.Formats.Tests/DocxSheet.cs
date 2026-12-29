using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using JET.Papers;

namespace JET.Formats.Tests;

// Word の文書の、Page 1 つ分。何枚の紙になるかは Word が決めるので、ここではわからない
internal sealed record DocxSheet(IReadOnlyList<OpenXmlElement> Elements, string Footer)
{
    public string Text => Join(Elements);

    public IReadOnlyList<Table> Tables => [.. Elements.OfType<Table>()];

    // その文字が書いてある段落
    public Paragraph Find(string text) =>
        Elements.SelectMany(element => element is Paragraph paragraph ? [paragraph] : element.Descendants<Paragraph>())
            .Single(paragraph => paragraph.InnerText.Contains(text));

    // 書くたびに、Word の規格に合っているかも確かめる
    public static IReadOnlyList<DocxSheet> Print(IWriter writer, Paper paper)
    {
        using var file = new MemoryStream();
        writer.Write(paper, file);

        using var document = WordprocessingDocument.Open(file, isEditable: false);
        var errors = new OpenXmlValidator(FileFormatVersions.Office2019).Validate(document);
        Assert.AreEqual("", string.Join('\n', errors.Select(error => $"{error.Path?.XPath}: {error.Description}")));

        return [.. Split(document.MainDocumentPart!)];
    }

    // セクションの設定がある所までが、1 つの Page になる
    private static IEnumerable<DocxSheet> Split(MainDocumentPart main)
    {
        var elements = new List<OpenXmlElement>();

        foreach (var element in main.Document!.Body!)
        {
            elements.Add(element);

            if ((element as SectionProperties ?? element.Descendants<SectionProperties>().FirstOrDefault()) is not { } section)
                continue;

            var footer = (FooterPart)main.GetPartById(section.GetFirstChild<FooterReference>()!.Id!);
            yield return new DocxSheet([.. elements], Join([footer.Footer!]));
            elements.Clear();
        }
    }

    private static string Join(IEnumerable<OpenXmlElement> elements) =>
        Sheet.Unify(string.Concat(elements.SelectMany(element => element.Descendants<Text>()).Select(text => text.Text))).Replace(" ", "");
}
