using JET.Formats.Pdf;
using JET.Papers;
using JET.Papers.Parts;
using JET.Papers.Rendering;

namespace JET.Formats.Tests;

// 小テストを知らない部品だけで、PDF の描き方を確かめる
[TestClass]
public sealed class PdfWriterTests
{
    private const string Long = "a very long English expression that certainly wraps onto the second line";
    private const double PaperWidth = 595;
    private const double Margin = 36;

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
    public void 並べた部品は_左から右へ進み_余りは次の行の左に置かれる()
    {
        var sheet = Print(new Page("表", new Grid(PerRow: 2, new Text("AA"), new Text("BB"), new Text("CC")))).Single();
        var (first, second, third) = (sheet.Find("AA"), sheet.Find("BB"), sheet.Find("CC"));

        Assert.IsLessThan(second.Left, first.Left);
        Assert.AreEqual(first.Bottom, second.Bottom, 0.1);
        Assert.AreEqual(first.Left, third.Left, 0.1);
        Assert.IsLessThan(first.Bottom, third.Bottom);
    }

    [TestMethod]
    public void 印を付けた中身は_何段あっても頭がそろう()
    {
        var sheet = Print(new Page("表", new Labeled("1.", new Column(new Text("HH"), new Text("HI"))))).Single();

        Assert.IsLessThan(sheet.Find("HH").Left, sheet.Find("1.").Left);
        Assert.AreEqual(sheet.Find("HH").Left, sheet.Find("HI").Left, 0.1);
    }

    [TestMethod]
    public void 色と大きさは_決めた部品にだけ付き_決めない項目は外側に従う()
    {
        var sheet = Print(new Page("表", new Column(new Loud(new Column(new Text("LOUD"), new Lined("INNER"))), new Text("PLAIN")))).Single();

        Assert.AreEqual(("#0000FF", 20), Looks("LOUD"));
        Assert.AreEqual(("#0000FF", 20), Looks("INNER"));
        Assert.AreEqual(("#000000", 10.5), Looks("PLAIN"));

        (string, double) Looks(string text)
        {
            var found = sheet.Find(text);
            return (found.Color, Math.Round(found.Size, 1));
        }
    }

    [TestMethod]
    public void 太字の指定をした部品は_太い字で刷られる()
    {
        // フォントの名前は読み取れないので、同じ文字でも太字のほうが幅が広いことで確かめる
        var sheet = Print(new Page("表", new Column(new Text("HHHH1"), new Thick("HHHH2")))).Single();

        Assert.IsGreaterThan(sheet.Find("HHHH1").Width * 1.02, sheet.Find("HHHH2").Width);
    }

    [TestMethod]
    public void 寄せ方の指定どおりに_左_中央_右へ置かれる()
    {
        var sheet = Print(new Page("表", new Column(new Text("HH"), new Centered("HH2"), new Righted("HH3")))).Single();

        Assert.AreEqual(Margin, sheet.Find("HH").Left, 2);
        Assert.AreEqual(PaperWidth / 2, (sheet.Find("HH2").Left + sheet.Find("HH2").Right) / 2, 2);
        Assert.AreEqual(PaperWidth - Margin, sheet.Find("HH3").Right, 2);
    }

    [TestMethod]
    public void 上と下の余白の分だけ_前後の部品と離れる()
    {
        double Distance(Part middle)
        {
            var sheet = Print(new Page("表", new Column(new Text("TOP"), middle, new Text("END")))).Single();
            return sheet.Find("TOP").Bottom - sheet.Find("END").Bottom;
        }

        Assert.AreEqual(Distance(new Text("x")) + 30 + 50, Distance(new Spaced("x")), 0.1);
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
            Set<Loud>(new() { Color = "#0000FF", FontSize = 20 });
            Set<Thick>(new() { Bold = true });
            Set<Centered>(new() { Align = Align.Center });
            Set<Righted>(new() { Align = Align.Right });
            Set<Spaced>(new() { Above = 30, Below = 50 });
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

    private sealed record Spaced(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }
}
