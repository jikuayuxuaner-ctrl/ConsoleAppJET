using System.Text;
using ConsoleAppJET;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace JET.Tests;

[TestClass]
public class WordParserTests
{
    [TestMethod]
    public void Parse_ValidLines_ReturnsTrimmedPairs()
    {
        const string input = """
            apple,りんご
              book , 本  
            """;

        var result = WordParser.Parse(new StringReader(input));

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(("apple", "りんご"), result[0]);
        Assert.AreEqual(("book", "本"), result[1]);
    }

    [TestMethod]
    public void Parse_SkipsInvalidAndBlankLines()
    {
        const string input = """

               
            no_comma_line
            a,b,c
            apple,
            ,りんご
            school,学校
            """;

        var result = WordParser.Parse(new StringReader(input));

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(("school", "学校"), result[0]);
    }

    [TestMethod]
    public void Parse_EmptyOrAllInvalid_ReturnsEmptyList()
    {
        const string input = """
            invalid line
            only_english,
            """;

        var result = WordParser.Parse(new StringReader(input));

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task ParseAsync_ValidAndInvalidLines_MatchesSyncBehavior()
    {
        const string input = """
            apple,りんご
            invalid
              computer , コンピュータ  
            """;

        var result = await WordParser.ParseAsync(new StringReader(input));

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(("apple", "りんご"), result[0]);
        Assert.AreEqual(("computer", "コンピュータ"), result[1]);
    }

    [TestMethod]
    public void ParseDocx_IgnoresTextOutsideTablesAndMergedHeaderRows()
    {
        using var stream = CreateDocxStream(body =>
        {
            // 枠外の文字列（カンマ付きであっても除外されること）
            body.AppendChild(new Paragraph(new Run(new Text("中1 英単語一覧"))));
            body.AppendChild(new Paragraph(new Run(new Text("outside,枠外データ"))));

            var table = new Table(
                // セル結合された見出し行（gridSpan=2, 1セル）→ 除外
                new TableRow(CreateCell("Starter 1~6", gridSpan: 2)),
                // 通常の左右1組
                new TableRow(CreateCell("hamburger"), CreateCell("ハンバーガー")),
                // カンマを含む単語・意味でも崩れないこと
                new TableRow(CreateCell("Oh, no!"), CreateCell("ああ、なんてこと！")),
                // セル結合された見出し行（Lesson / Part）→ 除外
                new TableRow(CreateCell("Lesson 1", gridSpan: 2)),
                new TableRow(CreateCell("Part 1", gridSpan: 2)),
                new TableRow(CreateCell("be good at"), CreateCell("～するのが得意")),
                // 3列グリッド相当の見出し行（gridSpan=3, 1セル）→ 除外
                new TableRow(CreateCell("Part 2", gridSpan: 3)),
                // 左セルが gridSpan=2、右セルが通常セルの左右1組 → 採用（先頭タブもトリム）
                new TableRow(
                    CreateCell("between", gridSpan: 2),
                    new TableCell(new Paragraph(new Run(new TabChar(), new Text("…の間に［で、を、の］"))))),
                // 空行（gridSpan付き空行・通常空行）→ 除外
                new TableRow(CreateCell("", gridSpan: 2), CreateCell("")),
                new TableRow(CreateCell("   "), CreateCell("   ")));

            body.AppendChild(table);
            // 表の後の枠外文字列 → 除外
            body.AppendChild(new Paragraph(new Run(new Text("footer,フッタ"))));
        });

        var result = WordParser.ParseDocx(stream);

        Assert.AreEqual(4, result.Count);
        Assert.AreEqual(("hamburger", "ハンバーガー"), result[0]);
        Assert.AreEqual(("Oh, no!", "ああ、なんてこと！"), result[1]);
        Assert.AreEqual(("be good at", "～するのが得意"), result[2]);
        Assert.AreEqual(("between", "…の間に［で、を、の］"), result[3]);
    }

    [TestMethod]
    public void ParseDocx_ExcludesHorizontalMergeContinueAndVerticalMergeRows()
    {
        using var stream = CreateDocxStream(body =>
        {
            var table = new Table(
                // 古い形式の横結合（Restart + Continue → 実効1セル）→ 除外
                new TableRow(
                    new TableCell(
                        new TableCellProperties(new HorizontalMerge { Val = MergedCellValues.Restart }),
                        new Paragraph(new Run(new Text("Lesson 2")))),
                    new TableCell(
                        new TableCellProperties(new HorizontalMerge { Val = MergedCellValues.Continue }),
                        new Paragraph())),
                // 縦結合（VerticalMerge）→ 除外
                new TableRow(
                    new TableCell(
                        new TableCellProperties(new VerticalMerge { Val = MergedCellValues.Restart }),
                        new Paragraph(new Run(new Text("merged")))),
                    CreateCell("結合")),
                // 3セル行 → 除外
                new TableRow(CreateCell("a"), CreateCell("b"), CreateCell("c")),
                // 正常な左右1組 → 採用
                new TableRow(CreateCell("apple"), CreateCell("リンゴ")));

            body.AppendChild(table);
        });

        var result = WordParser.ParseDocx(stream);

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(("apple", "リンゴ"), result[0]);
    }

    [TestMethod]
    public async Task ParseFileAsync_DispatchesTxtAndDocxByExtension()
    {
        using var txtStream = new MemoryStream(Encoding.UTF8.GetBytes("apple,りんご\nbook,本\n"));
        var txtResult = await WordParser.ParseFileAsync(txtStream, "words.txt");

        Assert.AreEqual(2, txtResult.Count);
        Assert.AreEqual(("apple", "りんご"), txtResult[0]);
        Assert.AreEqual(("book", "本"), txtResult[1]);

        using var docxStream = CreateDocxStream(body =>
        {
            body.AppendChild(new Table(
                new TableRow(CreateCell("Lesson 1", gridSpan: 2)),
                new TableRow(CreateCell("school"), CreateCell("学校"))));
        });
        using var nonSeekable = new NonSeekableReadStream(docxStream);

        var docxResult = await WordParser.ParseFileAsync(nonSeekable, "WORDS.DOCX");

        Assert.AreEqual(1, docxResult.Count);
        Assert.AreEqual(("school", "学校"), docxResult[0]);
    }

    [TestMethod]
    public async Task ParseFilesAsync_CombinesMultipleWordAndTextFilesInOrder()
    {
        using var docx1 = CreateDocxStream(body =>
        {
            body.AppendChild(new Table(
                new TableRow(CreateCell("Lesson 1", gridSpan: 2)),
                new TableRow(CreateCell("apple"), CreateCell("リンゴ")),
                new TableRow(CreateCell("book"), CreateCell("本"))));
        });
        using var docx2 = CreateDocxStream(body =>
        {
            body.AppendChild(new Table(
                new TableRow(CreateCell("Lesson 2", gridSpan: 3)),
                new TableRow(CreateCell("flute", gridSpan: 2), CreateCell("フルート"))));
        });
        using var txt = new MemoryStream(Encoding.UTF8.GetBytes("school,学校\n"));

        var result = await WordParser.ParseFilesAsync(
        [
            (docx1, "grade1.docx"),
            (docx2, "grade2.docx"),
            (txt, "extra.txt"),
        ]);

        Assert.AreEqual(4, result.Count);
        Assert.AreEqual(("apple", "リンゴ"), result[0]);
        Assert.AreEqual(("book", "本"), result[1]);
        Assert.AreEqual(("flute", "フルート"), result[2]);
        Assert.AreEqual(("school", "学校"), result[3]);
    }

    [TestMethod]
    public void FormatLoadedFilesSummary_FormatsByFileCount()
    {
        Assert.AreEqual(
            "text / Wordファイルを選択してください",
            WordParser.FormatLoadedFilesSummary([], 0));

        Assert.AreEqual(
            "grade1.docx（10単語）",
            WordParser.FormatLoadedFilesSummary(["grade1.docx"], 10));

        Assert.AreEqual(
            "grade1.docx, grade2.docx（25単語）",
            WordParser.FormatLoadedFilesSummary(["grade1.docx", "grade2.docx"], 25));

        Assert.AreEqual(
            "grade1.docx ほか2件（40単語）",
            WordParser.FormatLoadedFilesSummary(["grade1.docx", "grade2.docx", "grade3.docx"], 40));
    }

    [TestMethod]
    public void MergeUniqueByEnglish_ExcludesIncomingExactEnglishMatchOnly()
    {
        var existing = new List<(string English, string Japanese)>
        {
            ("apple", "リンゴ"),
            ("big", "大きい"),
            ("May", "五月"),
        };

        var incoming = new List<(string English, string Japanese)>
        {
            ("apple", "りんご（別の訳）"), // 英単語完全一致 → 除外（既存を優先）
            ("large", "大きい"),           // 日本語完全一致・英単語異なる → 残す
            ("may", "～かもしれない"),      // 大文字小文字が異なる（完全一致ではない） → 残す
            ("book", "本"),                // 新規 → 残す
            ("book", "書物"),              // 同一追加バッチ内の英単語完全一致 → 後発を除外
        };

        var (added, skipped) = WordParser.MergeUniqueByEnglish(existing, incoming);

        Assert.AreEqual(2, skipped);
        Assert.AreEqual(3, added.Count);
        Assert.AreEqual(("large", "大きい"), added[0]);
        Assert.AreEqual(("may", "～かもしれない"), added[1]);
        Assert.AreEqual(("book", "本"), added[2]);
    }

    private static TableCell CreateCell(string text, int? gridSpan = null)
    {
        var cell = new TableCell();
        if (gridSpan.HasValue)
            cell.AppendChild(new TableCellProperties(new GridSpan { Val = gridSpan.Value }));

        cell.AppendChild(new Paragraph(new Run(new Text(text))));
        return cell;
    }

    private static MemoryStream CreateDocxStream(Action<Body> buildBody)
    {
        var ms = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, autoSave: true))
        {
            var mainPart = doc.AddMainDocumentPart();
            mainPart.Document = new Document(new Body());
            buildBody(mainPart.Document.Body!);
            mainPart.Document.Save();
        }

        ms.Position = 0;
        return ms;
    }

    private sealed class NonSeekableReadStream(Stream inner) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
