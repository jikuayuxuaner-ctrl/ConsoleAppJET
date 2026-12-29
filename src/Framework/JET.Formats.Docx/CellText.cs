using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Wordprocessing;

namespace JET.Formats.Docx;

// セルに書かれた文字。中の改行は、空白 1 つでつなぐ
internal static class CellText
{
    public static string Read(TableCell cell) => string.Join(' ', cell.Elements<Paragraph>()
        .SelectMany(paragraph => string.Concat(paragraph.Descendants().Select(Letters)).Split('\n'))
        .Select(line => line.Trim())
        .Where(line => line.Length > 0));

    private static string Letters(OpenXmlElement element) => element switch
    {
        // ふりがなは、本文ではない
        Text text when !text.Ancestors<RubyContent>().Any() => text.Text,
        Break or CarriageReturn => "\n",
        TabChar => "\t",
        NoBreakHyphen => "-",
        _ => "",
    };
}
