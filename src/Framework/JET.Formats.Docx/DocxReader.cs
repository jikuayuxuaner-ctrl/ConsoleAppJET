using System.Xml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using JET.Sources;

namespace JET.Formats.Docx;

// 本文の表を読む。表の 1 行が、1 行になる。表の外の文字は読まない
public sealed class DocxReader : IReader
{
    public Source Read(Stream file)
    {
        // docx は前後に行き来しながら読む。戻れないファイルもあるので、先に写す
        using var copy = new MemoryStream();
        file.CopyTo(copy);

        try
        {
            using var document = WordprocessingDocument.Open(copy, isEditable: false);
            var body = document.MainDocumentPart?.Document?.Body ?? throw new InvalidDataException("本文がありません");

            return new([.. body.Elements<Table>().SelectMany(TableLines.Read)]);
        }
        catch (Exception error) when (error is FileFormatException or InvalidDataException or XmlException)
        {
            throw new FormatException("Word のファイル（.docx）として読めません", error);
        }
    }
}
