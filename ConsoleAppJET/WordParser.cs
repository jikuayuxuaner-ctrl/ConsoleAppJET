using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ConsoleAppJET;

public static class WordParser
{
    public static List<(string English, string Japanese)> Parse(TextReader reader)
    {
        var result = new List<(string English, string Japanese)>();

        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var entry = ParseLine(line);
            if (entry != null)
                result.Add(entry.Value);
        }

        return result;
    }

    public static async Task<List<(string English, string Japanese)>> ParseAsync(TextReader reader)
    {
        var result = new List<(string English, string Japanese)>();

        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            var entry = ParseLine(line);
            if (entry != null)
                result.Add(entry.Value);
        }

        return result;
    }

    // Wordファイル（.docx）から表内の単語ペア（左右1組）を読み込む
    // ・表の枠外にある文字列は除外
    // ・行全体がセル結合された見出し行（Starter / Lesson / Part 等）や空行は除外
    // ・左セルに gridSpan=2 等が付いていても左右2セル（実効2セル）の組であれば単語ペアとして読み込む
    public static List<(string English, string Japanese)> ParseDocx(Stream stream)
    {
        if (!stream.CanSeek)
        {
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            buffer.Position = 0;
            return ParseSeekableDocx(buffer);
        }

        return ParseSeekableDocx(stream);
    }

    public static async Task<List<(string English, string Japanese)>> ParseDocxAsync(Stream stream)
    {
        if (!stream.CanSeek)
        {
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            buffer.Position = 0;
            return await Task.Run(() => ParseSeekableDocx(buffer));
        }

        return await Task.Run(() => ParseSeekableDocx(stream));
    }

    // 拡張子に応じて text / Word (.docx) を自動判別して読み込む
    public static async Task<List<(string English, string Japanese)>> ParseFileAsync(
        Stream stream,
        string fileName)
    {
        string ext = Path.GetExtension(fileName);

        if (string.Equals(ext, ".docx", StringComparison.OrdinalIgnoreCase))
            return await ParseDocxAsync(stream);

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        return await ParseAsync(reader);
    }

    // 複数ファイル（Word / text 混在可）をまとめて読み込む
    public static async Task<List<(string English, string Japanese)>> ParseFilesAsync(
        IEnumerable<(Stream Stream, string FileName)> files)
    {
        var result = new List<(string English, string Japanese)>();

        foreach (var (stream, fileName) in files)
            result.AddRange(await ParseFileAsync(stream, fileName));

        return result;
    }

    // 英単語の完全一致のみ後発側を除外してマージする（日本語の完全一致は除外しない）
    public static (List<(string English, string Japanese)> Added, int SkippedDuplicateCount) MergeUniqueByEnglish(
        IReadOnlyList<(string English, string Japanese)> existingWords,
        IEnumerable<(string English, string Japanese)> incomingWords)
    {
        var seenEnglish = new HashSet<string>(
            existingWords.Select(w => w.English),
            StringComparer.Ordinal);

        var added = new List<(string English, string Japanese)>();
        int skipped = 0;

        foreach (var entry in incomingWords)
        {
            if (seenEnglish.Add(entry.English))
                added.Add(entry);
            else
                skipped++;
        }

        return (added, skipped);
    }

    public static string FormatLoadedFilesSummary(IReadOnlyList<string> fileNames, int wordCount) =>
        fileNames.Count switch
        {
            0 => "text / Wordファイルを選択してください",
            1 => $"{fileNames[0]}（{wordCount}単語）",
            2 => $"{fileNames[0]}, {fileNames[1]}（{wordCount}単語）",
            _ => $"{fileNames[0]} ほか{fileNames.Count - 1}件（{wordCount}単語）",
        };

    private static List<(string English, string Japanese)> ParseSeekableDocx(Stream seekableStream)
    {
        var result = new List<(string English, string Japanese)>();

        using var document = WordprocessingDocument.Open(seekableStream, isEditable: false);
        var body = document.MainDocumentPart?.Document?.Body;
        if (body == null)
            return result;

        // 枠外（テーブル外）の段落は無視し、表（Table）のみを対象とする
        foreach (var table in body.Elements<Table>())
            ParseTable(table, result);

        return result;
    }

    private static void ParseTable(Table table, List<(string English, string Japanese)> result)
    {
        foreach (var row in table.Elements<TableRow>())
        {
            var rawCells = row.Elements<TableCell>().ToList();

            // 縦方向にセル結合されている行は除外
            if (rawCells.Any(c => c.TableCellProperties?.VerticalMerge != null))
                continue;

            // 古い形式の横結合（HorizontalMerge=Continue）の継続ダミーセルを除いた実効セル一覧
            var effectiveCells = rawCells
                .Where(c => c.TableCellProperties?.HorizontalMerge?.Val?.Value != MergedCellValues.Continue)
                .ToList();

            // 行全体が1セルに結合された見出し行（Lesson 1 / Part 1 等）や2列以外は除外
            if (effectiveCells.Count != 2)
                continue;

            string english = ExtractCellText(effectiveCells[0]);
            string japanese = ExtractCellText(effectiveCells[1]);

            if (english.Length > 0 && japanese.Length > 0)
                result.Add((english, japanese));
        }
    }

    private static IEnumerable<string> ExtractParagraphLines(Paragraph paragraph)
    {
        var sb = new StringBuilder();

        foreach (var node in paragraph.Descendants<OpenXmlElement>())
        {
            if (node is Text text)
            {
                sb.Append(text.Text);
            }
            else if (node is Break or CarriageReturn)
            {
                yield return sb.ToString();
                sb.Clear();
            }
            else if (node is TabChar)
            {
                sb.Append('\t');
            }
        }

        yield return sb.ToString();
    }

    private static string ExtractCellText(TableCell cell)
    {
        var lines = cell.Elements<Paragraph>()
            .SelectMany(ExtractParagraphLines)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0);

        return string.Join(" ", lines);
    }

    private static (string English, string Japanese)? ParseLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        string[] parts = line.Split(',');

        if (parts.Length != 2)
            return null;

        string english = parts[0].Trim();
        string japanese = parts[1].Trim();

        if (english.Length == 0 || japanese.Length == 0)
            return null;

        return (english, japanese);
    }
}
