using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using JET.Papers;
using JET.Papers.Rendering;
using Page = JET.Papers.Page;

namespace JET.Formats.Docx;

// 用紙の Page を、Word のセクションにする。セクションごとに、新しい紙から始まり、フッターを持てる
public sealed class DocxWriter(StyleSheet<DocxStyle> styles) : IWriter
{
    private const string FontFamily = "Yu Gothic";

    private readonly DocxPartRenderer renderer = new(styles);

    public void Write(Paper paper, Stream destination)
    {
        // docx は前後に行き来しながら書く。戻れない書き込み先もあるので、書き終えてから写す
        using var file = new MemoryStream();

        using (var document = WordprocessingDocument.Create(file, WordprocessingDocumentType.Document))
            Compose(document.AddMainDocumentPart(), paper);

        file.WriteTo(destination);
    }

    private void Compose(MainDocumentPart main, Paper paper)
    {
        main.AddNewPart<StyleDefinitionsPart>().Styles = Fonts();
        main.AddNewPart<DocumentSettingsPart>().Settings = CurrentWord();

        var body = new Body();
        main.Document = new Document(body);

        for (var i = 0; i < paper.Pages.Count; i++)
        {
            var page = paper.Pages[i];
            var section = Section(main, page);
            var end = Thin.Paragraph();

            body.Append(renderer.RenderContent(page));
            body.Append(end);

            // 最後のセクションの設定だけは、段落の中ではなく、本文の終わりに置く決まりになっている
            if (i == paper.Pages.Count - 1)
                body.Append(section);
            else
                end.ParagraphProperties!.SectionProperties = section;
        }
    }

    // A4 縦で、余白は 36pt。長さの単位は 1/20 pt
    private SectionProperties Section(MainDocumentPart main, Page page) => new(
        new FooterReference { Type = HeaderFooterValues.Default, Id = AddFooter(main, page) },
        new SectionType { Val = SectionMarkValues.NextPage },
        new PageSize { Width = 11906, Height = 16838 },
        new PageMargin { Top = 720, Bottom = 720, Left = 720, Right = 720, Header = 360, Footer = 360, Gutter = 0 });

    // フッターのない Page にも空のものを付ける。付けないと、前の Page のフッターが出てしまう
    private string AddFooter(MainDocumentPart main, Page page)
    {
        var part = main.AddNewPart<FooterPart>();
        part.Footer = new Footer([.. renderer.RenderFooter(page) ?? [], Thin.Paragraph()]);

        return main.GetIdOfPart(part);
    }

    private static Styles Fonts() => new(new DocDefaults(new RunPropertiesDefault(new RunPropertiesBaseStyle(
        new RunFonts { Ascii = FontFamily, HighAnsi = FontFamily, EastAsia = FontFamily }))));

    // これがないと、Word が古い文書とみなし「互換モード」で開く
    private static Settings CurrentWord() => new(new Compatibility(new CompatibilitySetting
    {
        Name = CompatSettingNameValues.CompatibilityMode,
        Uri = "http://schemas.microsoft.com/office/word",
        Val = "15",
    }));
}
