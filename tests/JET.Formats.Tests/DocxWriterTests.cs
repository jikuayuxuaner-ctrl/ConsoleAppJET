using System.IO.Compression;
using DocumentFormat.OpenXml.Wordprocessing;
using JET.Formats.Docx;
using JET.Papers;
using JET.Papers.Parts;
using JET.Papers.Rendering;
using Column = JET.Papers.Parts.Column;
using Page = JET.Papers.Page;
using Text = JET.Papers.Parts.Text;

namespace JET.Formats.Tests;

// 小テストを知らない部品だけで、Word の文書の組み立て方を確かめる。
// 紙の上での位置は Word が決めるので、ここでは Word への頼み方を見る。長さの単位は 1/20 pt
[TestClass]
public sealed class DocxWriterTests
{
    [TestMethod]
    public void 並べた部品は_左から右へ進み_余りは次の行の左に置かれる()
    {
        var table = Print(new Grid(PerRow: 2, new Text("AA"), new Text("BB"), new Text("CC"))).Tables.Single();

        Assert.AreEqual("[AA][BB]\n[CC][]", Draw(table));
    }

    [TestMethod]
    public void 片方だけ段数が多くても_最後の段は同じ行に並ぶ()
    {
        var hinted = new Column(new Text("dog"), new Text("hint"), new Lined("DD"));

        var table = Print(new Grid(PerRow: 2, Ask("apple", "AA"), hinted)).Tables.Single();

        Assert.AreEqual("[][dog]\n[apple][hint]\n[AA][DD]", Draw(table));
    }

    [TestMethod]
    public void 下に寄せるのは最後の段だけで_ほかの段は番号の高さがそろうように上に寄せる()
    {
        var two = Print(new Grid(PerRow: 2, Ask("apple", "AA"), Ask("dog", "DD"))).Tables.Single();
        var one = Print(new Grid(PerRow: 2, new Text("a"), new Text("b"))).Tables.Single();

        Assert.AreEqual("上上,下下", Places(two));
        Assert.AreEqual("上上", Places(one));

        static string Places(Table table) => string.Join(',', table.Elements<TableRow>().Select(row =>
            string.Concat(row.Elements<TableCell>().Select(cell =>
                cell.TableCellProperties!.TableCellVerticalAlignment?.Val! == TableVerticalAlignmentValues.Bottom ? "下" : "上"))));
    }

    [TestMethod]
    public void 表が続いても_1つの表につながらないように_間に段落が入る()
    {
        var sheet = Print(new Column(new Grid(PerRow: 1, new Text("a")), new Grid(PerRow: 2, new Text("b"))));

        Assert.HasCount(2, sheet.Tables);
        Assert.IsInstanceOfType<Paragraph>(sheet.Tables[0].NextSibling());
    }

    [TestMethod]
    public void 表の中に表を置いても_書き出せる()
    {
        var table = Print(new Grid(PerRow: 2, new Grid(PerRow: 2, new Text("a"), new Text("b")))).Tables.Single();

        Assert.AreEqual("[a][b]", Draw(table.Descendants<Table>().Single()));
        // マスが表で終わっていると、Word は壊れたファイルとみなす
        Assert.IsTrue(table.Descendants<TableCell>().All(cell => cell.LastChild is Paragraph));
    }

    [TestMethod]
    public void 印は最初の段落に一度だけ付き_中身の頭はそろう()
    {
        var sheet = Print(new Labeled("1.", new Column(new Text("AA"), new Text("BB"))));

        Assert.AreEqual("1.AABB", sheet.Text);
        Assert.AreEqual(("400", "400"), IndentOf(sheet, "AA"));
        Assert.AreEqual(("400", null), IndentOf(sheet, "BB"));
    }

    [TestMethod]
    public void 印を入れ子にすると_内側の中身はその分だけ深く下がる()
    {
        var sheet = Print(new Labeled("1.", new Labeled("(1)", new Column(new Text("AA"), new Text("BB")))));

        Assert.AreEqual("1.(1)AABB", sheet.Text);
        Assert.AreEqual(("800", "800"), IndentOf(sheet, "AA"));
        Assert.AreEqual(("800", null), IndentOf(sheet, "BB"));
        Assert.AreEqual("400,800", string.Join(',', sheet.Find("AA").Descendants<TabStop>().Select(stop => stop.Position!.Value)));
    }

    [TestMethod]
    public void 色と大きさは_決めた部品にだけ付き_決めない項目は外側に従う()
    {
        var sheet = Print(new Column(new Loud(new Column(new Text("LOUD"), new Small("INNER"), new Green("GREEN"))), new Text("PLAIN")));

        Assert.AreEqual(("0000FF", "40"), Looks("LOUD"));
        Assert.AreEqual(("0000FF", "16"), Looks("INNER"));
        Assert.AreEqual(("008000", "40"), Looks("GREEN"));
        Assert.AreEqual((null, "21"), Looks("PLAIN"));

        (string?, string?) Looks(string text)
        {
            var look = sheet.Find(text).GetFirstChild<Run>()!.RunProperties!;
            return (look.Color?.Val?.Value, look.FontSize?.Val?.Value);
        }
    }

    [TestMethod]
    public void 太字と寄せ方の指定どおりになる()
    {
        var sheet = Print(new Column(new Text("PLAIN"), new Thick("BOLD"), new Centered("MIDDLE"), new Righted("RIGHT")));

        Assert.IsNull(sheet.Find("PLAIN").Descendants<Bold>().SingleOrDefault());
        Assert.IsTrue(sheet.Find("BOLD").Descendants<Bold>().Single().Val!.Value);
        Assert.IsNull(sheet.Find("PLAIN").ParagraphProperties!.Justification);
        Assert.IsTrue(sheet.Find("MIDDLE").ParagraphProperties!.Justification!.Val! == JustificationValues.Center);
        Assert.IsTrue(sheet.Find("RIGHT").ParagraphProperties!.Justification!.Val! == JustificationValues.Right);
    }

    [TestMethod]
    public void 上の余白は最初の段落に_下の余白と下線は最後の段落に付く()
    {
        var sheet = Print(new Spaced(new Column(new Text("AA"), new Text("BB"))));
        var (first, last) = (sheet.Find("AA").ParagraphProperties!, sheet.Find("BB").ParagraphProperties!);

        Assert.AreEqual(("600", null), (first.SpacingBetweenLines?.Before?.Value, first.SpacingBetweenLines?.After?.Value));
        Assert.AreEqual((null, "1000"), (last.SpacingBetweenLines?.Before?.Value, last.SpacingBetweenLines?.After?.Value));
        Assert.IsNull(first.ParagraphBorders);
        Assert.AreEqual((8u, "123456"), (last.ParagraphBorders!.BottomBorder!.Size!.Value, last.ParagraphBorders.BottomBorder.Color!.Value));
    }

    [TestMethod]
    public void 余白のある部品を入れ子にすると_余白は足し合わされる()
    {
        var spacing = Print(new Spaced(new Spaced(new Text("AA")))).Find("AA").ParagraphProperties!.SpacingBetweenLines!;

        Assert.AreEqual(("1200", "2000"), (spacing.Before?.Value, spacing.After?.Value));
    }

    [TestMethod]
    public void 表だけの部品でも_余白と下線が付く()
    {
        var sheet = Print(new Spaced(new Grid(PerRow: 1, new Text("AA"))));
        var (above, below) = (sheet.Tables.Single().PreviousSibling<Paragraph>()!, sheet.Tables.Single().NextSibling<Paragraph>()!);

        Assert.AreEqual("600", above.ParagraphProperties!.SpacingBetweenLines!.Before!.Value);
        Assert.AreEqual("1000", below.ParagraphProperties!.SpacingBetweenLines!.After!.Value);
        Assert.IsNotNull(below.ParagraphProperties.ParagraphBorders);
    }

    [TestMethod]
    public void 下線の部品が続いても_一つずつに線を引く()
    {
        // Word は、同じ線の段落が続くと、間の線を頼まない限り最後の 1 本しか引かない
        var sheet = Print(new Column(new Lined("AA"), new Lined("BB")));

        Assert.IsNotNull(sheet.Find("AA").ParagraphProperties!.ParagraphBorders!.BetweenBorder);
    }

    [TestMethod]
    public void 隠した部品は_下線だけが残り_文字はファイルのどこにも入らない()
    {
        var page = new Page("表", new Grid(PerRow: 2, Ask("dog", "SECRET"))) { Footer = new Lined("SECRET") }.Hide<Lined>();
        using var file = new MemoryStream();
        new DocxWriter(new Styles()).Write(new Paper(page), file);

        using var zip = new ZipArchive(file);
        var parts = zip.Entries.Select(entry => new StreamReader(entry.Open()).ReadToEnd()).ToList();

        Assert.IsTrue(parts.Any(part => part.Contains("dog") && part.Contains("w:bottom ")));
        Assert.IsFalse(parts.Any(part => part.Contains("SECRET")));
    }

    [TestMethod]
    public void 横に並ぶ組は_紙の終わりで途中から切れないように頼む()
    {
        var rows = Print(new Grid(PerRow: 1, Ask("apple", "AA"), Ask("dog", "DD"))).Tables.Single().Elements<TableRow>().ToList();

        Assert.IsTrue(rows.All(row => row.Descendants<CantSplit>().Any()));
        // 問題文は記入欄と離れない。記入欄は、次の設問と離れてもよい
        CollectionAssert.AreEqual(new[] { true, false, true, false }, rows.Select(row => row.Descendants<KeepNext>().Any()).ToList());
    }

    [TestMethod]
    public void 途中で切ってよい組は_紙の終わりで切れてもよい()
    {
        var table = Print(new Grid(PerRow: 1, Ask("apple", "AA")) { MaySplit = true }).Tables.Single();

        Assert.IsFalse(table.Descendants<CantSplit>().Any() || table.Descendants<KeepNext>().Any());
    }

    [TestMethod]
    public void 見出しは_次の部品と離れないように頼む()
    {
        var sheet = Print(new Column(new Heading("HEAD"), new Text("body")));

        Assert.IsNotNull(sheet.Find("HEAD").ParagraphProperties!.KeepNext);
        Assert.IsNull(sheet.Find("body").ParagraphProperties!.KeepNext);
    }

    [TestMethod]
    public void Pageごとに新しい紙から始まり_フッターは自分のPageにだけ付く()
    {
        var sheets = DocxSheet.Print(new DocxWriter(new Styles()), new Paper(
            new Page("1", new Text("one")) { Footer = new Text("F1") },
            new Page("2", new Text("two")),
            new Page("3", new Text("three")) { Footer = new Text("F3") }));

        Assert.AreEqual("one/F1, two/, three/F3", string.Join(", ", sheets.Select(sheet => $"{sheet.Text}/{sheet.Footer}")));
        Assert.IsTrue(sheets.All(sheet => sheet.Elements[^1].Descendants<SectionType>().Single().Val! == SectionMarkValues.NextPage));
    }

    [TestMethod]
    public void 同じ中身のPageが続いても_どちらも書き出す()
    {
        var page = new Page("1", new Text("same"));

        Assert.HasCount(2, DocxSheet.Print(new DocxWriter(new Styles()), new Paper(page, page)));
    }

    [TestMethod]
    public void 中身のない部品があっても_失敗せずに残りを書き出す()
    {
        var sheet = Print(new Column(
            new Labeled("1.", new Column()), new Spaced(new Column()), new Grid(PerRow: 2), new Grid(PerRow: 2, new Column()), new Text("next")));

        Assert.AreEqual("next", sheet.Text);
    }

    [TestMethod]
    public void 前にしか進めない書き込み先にも書けて_書き終えても閉じない()
    {
        using var destination = new OneWay();

        new DocxWriter(new Styles()).Write(new Paper(new Page("1", new Text("a"))), destination);

        Assert.IsFalse(destination.Closed);
        Assert.IsGreaterThan(0, destination.Count);
    }

    private static DocxSheet Print(Part content) =>
        DocxSheet.Print(new DocxWriter(new Styles()), new Paper(new Page("表", content))).Single();

    // マスを [ ] で囲み、表の形のまま文字にする
    private static string Draw(Table table) => string.Join('\n', table.Elements<TableRow>().Select(row =>
        string.Concat(row.Elements<TableCell>().Select(cell => $"[{cell.InnerText}]"))));

    private static (string? Left, string? Hanging) IndentOf(DocxSheet sheet, string text)
    {
        var indentation = sheet.Find(text).ParagraphProperties!.Indentation!;
        return (indentation.Left?.Value, indentation.Hanging?.Value);
    }

    private static Part Ask(string question, string lined) => new Column(new Text(question), new Lined(lined));

    private sealed class Styles : StyleSheet<DocxStyle>
    {
        public Styles()
            : base(standard: new() { FontSize = 10.5f })
        {
            Set<Lined>(new() { Underline = 0.75f });
            Set<Heading>(new() { KeepWithNext = true });
            Set<Loud>(new() { Color = "#0000FF", FontSize = 20 });
            Set<Small>(new() { FontSize = 8 });
            Set<Green>(new() { Color = "#008000" });
            Set<Thick>(new() { Bold = true });
            Set<Centered>(new() { Align = Align.Center });
            Set<Righted>(new() { Align = Align.Right });
            Set<Spaced>(new() { Above = 30, Below = 50, Underline = 1, UnderlineColor = "#123456" });
        }
    }

    private sealed record Lined(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Heading(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Loud(Part Body) : Component
    {
        public override Part Build() => Body;
    }

    private sealed record Small(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Green(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Thick(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Centered(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Righted(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Spaced(Part Body) : Component
    {
        public override Part Build() => Body;
    }

    // 書き足せるだけで、読むことも戻ることもできない書き込み先
    private sealed class OneWay : Stream
    {
        public bool Closed { get; private set; }

        public long Count { get; private set; }

        public override bool CanRead => false;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => Count += count;

        protected override void Dispose(bool disposing) => Closed = true;
    }
}
