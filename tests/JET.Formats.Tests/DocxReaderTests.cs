using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using JET.Formats.Docx;
using JET.Sources.Tests;

namespace JET.Formats.Tests;

// 先生が用意した Word の単語表を読む。
//
// ■ 読むもの:   本文の表。1 行ずつ、セルの文字を左から並べる
// ■ 読まないもの: 表の外の文字、何も書いていない行
//
// 結合されたセルは、見た目のとおりに読む。
//
//     横に結合   ─→ 1 つのセル
//     縦に結合   ─→ どの行にも、同じ文字が書いてある
[TestClass]
public sealed class DocxReaderTests
{
    [TestMethod]
    public void 単語と意味を並べた表を_行ごとに読む()
    {
        Assert.AreEqual(
            "[hamburger][ハンバーガー]\n[Oh, no!][ああ、なんてこと！]\n",
            Read(new Table(
                Row(Cell("hamburger"), Cell("ハンバーガー")),
                Row(Cell("Oh, no!"), Cell("ああ、なんてこと！")))));
    }

    [TestMethod]
    public void 表の外に書いた題名や注意書きは_読まない()
    {
        Assert.AreEqual(
            "[apple][りんご]\n",
            Read(Paragraph("中1 英単語一覧"), new Table(Row(Cell("apple"), Cell("りんご"))), Paragraph("footer,フッタ")));
    }

    [TestMethod]
    public void 表がいくつあっても_上から順に読む()
    {
        Assert.AreEqual(
            "[apple][りんご]\n[dog][犬]\n",
            Read(new Table(Row(Cell("apple"), Cell("りんご"))), Paragraph(""), new Table(Row(Cell("dog"), Cell("犬")))));
    }

    [TestMethod]
    public void 単語として使えない行も_捨てずに書いてあったとおり渡す()
    {
        Assert.AreEqual(
            "[a][b][c]\n[apple][]\n",
            Read(new Table(Row(Cell("a"), Cell("b"), Cell("c")), Row(Cell("apple"), Cell("")))));
    }

    [TestMethod]
    public void 何も書いていない行は_数えない()
    {
        Assert.AreEqual("", Read(new Table(Row(Cell("", Wide(2)), Cell("")), Row(Cell("   "), Cell("\u3000")))));
    }

    [TestMethod]
    public void 横に結合した見出しは_1つの文字として読む()
    {
        Assert.AreEqual(
            "[Lesson 1]\n[Lesson 2]\n[between][…の間に]\n",
            Read(new Table(
                Row(Cell("Lesson 1", Wide(2))),
                Row(Cell("Lesson 2", new HorizontalMerge { Val = MergedCellValues.Restart }), Cell("", new HorizontalMerge())),
                Row(Cell("between", Wide(2)), Cell("…の間に")))));
    }

    [TestMethod]
    public void 縦に結合した単語は_どの意味の行にも同じ単語が付く()
    {
        Assert.AreEqual(
            "[run][走る]\n[run][経営する]\n[run][流れる]\n[dog][犬]\n",
            Read(new Table(
                Row(Cell("run", StartsDown()), Cell("走る")),
                Row(Cell("", new VerticalMerge()), Cell("経営する")),
                Row(Cell("", new VerticalMerge { Val = MergedCellValues.Continue }), Cell("流れる")),
                Row(Cell("dog"), Cell("犬")))));
    }

    [TestMethod]
    public void 幅の違うセルや字下げした行があっても_縦の結合は同じ列の上を見る()
    {
        Assert.AreEqual(
            "[1][run][走る]\n[2 番目][走る]\n[走る]\n",
            Read(new Table(
                Row(Cell("1"), Cell("run"), Cell("走る", StartsDown())),
                Row(Cell("2 番目", Wide(2)), Cell("", new VerticalMerge())),
                new TableRow(
                    new TableRowProperties(new GridBefore { Val = 2 }),
                    Cell("", new VerticalMerge())))));
    }

    [TestMethod]
    public void セルの中の改行は空白でつなぎ_前後の空白は除く()
    {
        var cell = new TableCell(
            new Paragraph(new Run(new TabChar(), new Text("走る"), new Break(), new Text("経営する "))),
            new Paragraph(),
            new Paragraph(new Run(new Text("流れる"))));

        Assert.AreEqual("[run][走る 経営する 流れる]\n", Read(new Table(Row(Cell("run"), cell))));
    }

    [TestMethod]
    public void 書式の都合で分かれた文字も_続けて読む()
    {
        var cell = new TableCell(new Paragraph(new Run(new Text("ap")), new Run(new RunProperties(new Bold()), new Text("ple"))));

        Assert.AreEqual("[apple]\n", Read(new Table(Row(cell))));
    }

    [TestMethod]
    public void ふりがなは読まず_漢字だけを読む()
    {
        var ruby = new Ruby(
            new RubyProperties(),
            new RubyContent(new Run(new Text("いぬ"))),
            new RubyBase(new Run(new Text("犬"))));

        Assert.AreEqual("[dog][犬]\n", Read(new Table(Row(Cell("dog"), new TableCell(new Paragraph(new Run(ruby)))))));
    }

    [TestMethod]
    public void 行の途中で切れないハイフンも_ハイフンとして読む()
    {
        var cell = new TableCell(new Paragraph(new Run(new Text("T"), new NoBreakHyphen(), new Text("shirt"))));

        Assert.AreEqual("[T-shirt][Tシャツ]\n", Read(new Table(Row(cell, Cell("Tシャツ")))));
    }

    [TestMethod]
    public void 表のない文書は_行がない()
    {
        Assert.AreEqual("", Read(Paragraph("apple,りんご")));
    }

    [TestMethod]
    public void 先頭に戻れないファイルでも読めて_読み終えても閉じない()
    {
        using var file = new OneWay(Document(new Table(Row(Cell("school"), Cell("学校")))));

        Assert.AreEqual("[school][学校]\n", new DocxReader().Read(file).Draw());
        Assert.IsFalse(file.Closed);
    }

    [TestMethod]
    public void Wordのファイルでなければ_空の結果にせず知らせる()
    {
        using var sheet = new MemoryStream();
        using (var workbook = SpreadsheetDocument.Create(sheet, SpreadsheetDocumentType.Workbook))
            workbook.AddWorkbookPart().Workbook = new();

        var whole = Document(Paragraph("途中で切れる"));

        var files = new (string Case, byte[] File)[]
        {
            ("空のファイル", []),
            ("名前だけ .docx にした txt", "apple,りんご"u8.ToArray()),
            ("途中までしかないファイル", whole[..(whole.Length / 2)]),
            ("名前だけ .docx にした Excel", sheet.ToArray()),
            ("中身の XML が壊れたファイル", WithContent("<w:document")),
            ("本文のないファイル", WithContent("""<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"/>""")),
        };

        foreach (var (name, file) in files)
        {
            var error = Assert.ThrowsExactly<FormatException>(() => new DocxReader().Read(new MemoryStream(file)), name);

            StringAssert.Contains(error.Message, "Word", name);
        }
    }

    private static string Read(params OpenXmlElement[] body) =>
        new DocxReader().Read(new MemoryStream(Document(body))).Draw();

    private static byte[] Document(params OpenXmlElement[] body)
    {
        using var file = new MemoryStream();
        using (var document = WordprocessingDocument.Create(file, WordprocessingDocumentType.Document))
            document.AddMainDocumentPart().Document = new Document(new Body(body));

        return file.ToArray();
    }

    private static byte[] WithContent(string xml)
    {
        using var file = new MemoryStream();
        using (var document = WordprocessingDocument.Create(file, WordprocessingDocumentType.Document))
            document.AddMainDocumentPart().FeedData(new MemoryStream(Encoding.UTF8.GetBytes(xml)));

        return file.ToArray();
    }

    private static Paragraph Paragraph(string text) => new(new Run(new Text(text)));

    private static TableRow Row(params TableCell[] cells) => new(cells.AsEnumerable<OpenXmlElement>());

    private static TableCell Cell(string text, params OpenXmlElement[] properties) =>
        new(new TableCellProperties(properties), Paragraph(text));

    private static GridSpan Wide(int columns) => new() { Val = columns };

    private static VerticalMerge StartsDown() => new() { Val = MergedCellValues.Restart };

    // 前へ読み進めるだけで、先頭に戻れないファイル
    private sealed class OneWay(byte[] file) : MemoryStream(file)
    {
        public bool Closed { get; private set; }

        public override bool CanSeek => false;

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        protected override void Dispose(bool disposing) => Closed = true;
    }
}
