using JET.Formats.Pdf;
using JET.Papers;
using JET.Papers.Rendering;
using JET.Papers.Parts;

namespace JET.Formats.Tests;

// 小テストを知らない部品だけで、PDF の描き方を確かめる
[TestClass]
public sealed class PdfWriterTests
{
    private const string Long = "a very long English expression that certainly wraps onto the second line";

    [TestMethod]
    [DataRow(Long, "x", "q", "x", DisplayName = "左の上だけが長い")]
    [DataRow("q", Long, "q", "x", DisplayName = "左の下だけが長い")]
    [DataRow("q", "x", "q", Long, DisplayName = "右の下だけが長い")]
    public void 片方だけが折り返しても_左右の下線の高さがそろう(string left, string leftLined, string right, string rightLined)
    {
        var sheet = Print(new Page("表", new Grid(PerRow: 2, Ask(left, leftLined), Ask(right, rightLined)))).Single();

        Assert.HasCount(2, sheet.Underlines);
        Assert.AreEqual(sheet.Underlines[0], sheet.Underlines[1], 0.1);
    }

    [TestMethod]
    public void 片方だけ段数が多くても_左右の下線の高さがそろう()
    {
        var hinted = new Column(new Text("dog"), new Text("hint"), new Lined("x"));

        var sheet = Print(new Page("表", new Grid(PerRow: 2, Ask("apple", "x"), hinted))).Single();

        Assert.HasCount(2, sheet.Underlines);
        Assert.AreEqual(sheet.Underlines[0], sheet.Underlines[1], 0.1);
    }

    [TestMethod]
    public void 印は_中身が何段あっても最初に一度だけ付く()
    {
        var sheet = Print(new Page("表", new Labeled("1.", new Column(new Text("a"), new Text("b"), new Text("c"))))).Single();

        Assert.AreEqual("1.abc", sheet.Text);
    }

    [TestMethod]
    public void 中身のない部品に印を付けても_失敗せずに残りが描かれる()
    {
        var sheet = Print(new Page("表", new Column(new Labeled("1.", new Column()), new Text("next")))).Single();

        Assert.AreEqual("next", sheet.Text);
    }

    [TestMethod]
    public void 隠した部品は_下線だけが残り_文字はPDFのどこにも入らない()
    {
        var page = new Page("表", new Grid(PerRow: 2, Ask("dog", "SECRET"))).Hide<Lined>();

        var sheet = Print(page).Single();

        Assert.IsTrue(sheet.Has("dog"));
        Assert.IsFalse(sheet.Has("SECRET"));
        Assert.HasCount(1, sheet.Underlines);
    }

    [TestMethod]
    public void 紙があふれても_どの紙にも同じフッターが付く()
    {
        var sheets = Print(new Page("表", Lines(150)) { Footer = new Text("F") });

        Assert.IsGreaterThan(1, sheets.Count);
        Assert.IsTrue(sheets.All(sheet => sheet.Footer == "F"));
    }

    [TestMethod]
    public void 紙の終わりがどこに来ても_横に並ぶ組は途中で切れず_直前の見出しも離れない()
    {
        // 上に置く行を 1 行ずつ増やし、紙の終わりの位置をずらす
        for (int lines = 25; lines <= 60; lines++)
        {
            var sheets = Print(new Page("表", new Column(
                Lines(lines), new Heading("HEAD"), new Grid(PerRow: 2, Ask($"QL {Long}", "AL"), Ask("QR", "AR")))));

            Assert.IsTrue(
                sheets.Any(sheet => new[] { "HEAD", "QL", "QR", "AL", "AR" }.All(sheet.Has)),
                $"{lines} 行のとき、2 枚に分かれた");
        }
    }

    [TestMethod]
    public void 見出しのあとに何もなくても_見出しは消えない()
    {
        var sheet = Print(new Page("表", new Column(new Text("a"), new Heading("HEAD")))).Single();

        Assert.AreEqual("aHEAD", sheet.Text);
    }

    [TestMethod]
    public void 途中で切ってよい組は_見出しと同じ紙から始まり_次の紙へ続く()
    {
        var sheets = Print(new Page("表", new Column(
            Lines(20), new Heading("HEAD"), new Grid(PerRow: 1, Lines(45, "row")) { MaySplit = true })));

        Assert.HasCount(2, sheets);
        Assert.IsTrue(sheets[0].Has("HEAD") && sheets[0].Has("row1") && sheets[1].Has("row45"));
    }

    [TestMethod]
    public void 紙の終わりがどこに来ても_途中で切ってよい組の見出しだけが残ることはない()
    {
        for (int lines = 25; lines <= 60; lines++)
        {
            var sheets = Print(new Page("表", new Column(
                Lines(lines), new Heading("HEAD"), new Grid(PerRow: 1, Lines(30, "row")) { MaySplit = true })));

            Assert.IsTrue(sheets.Any(sheet => sheet.Has("HEAD") && sheet.Has("row1")), $"{lines} 行のとき、見出しだけが残った");
        }
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void 一枚に入り切らない組は_失敗せずに次の紙へ続く(bool maySplit)
    {
        string passage = string.Join(" ", Enumerable.Repeat("passage", 1500));

        var sheets = Print(new Page("表", new Column(
            new Heading("HEAD"), new Grid(PerRow: 2, Ask($"{passage} END", "AL"), Ask("QR", "AR")) { MaySplit = maySplit })));

        Assert.IsGreaterThan(1, sheets.Count);
        Assert.IsTrue(sheets[^1].Has("END") && sheets[^1].Has("AL") && sheets[^1].Has("AR"));
    }

    private static Part Ask(string question, string lined) => new Column(new Text(question), new Lined(lined));

    private static Column Lines(int count, string text = "-") =>
        new([.. Enumerable.Range(1, count).Select(i => new Text($"{text}{i}"))]);

    private static IReadOnlyList<Sheet> Print(Page page) =>
        Sheet.Print(new PdfWriter(new Styles()), new Paper(page));

    private sealed class Styles : StyleSheet<PdfStyle>
    {
        public Styles()
            : base(standard: new() { FontSize = 10.5f })
        {
            Set<Lined>(new() { Underline = 0.75f });
            Set<Heading>(new() { KeepWithNext = true });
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
}
