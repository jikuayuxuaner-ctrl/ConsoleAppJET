using JET.Formats.Pdf;
using JET.Papers;
using JET.Papers.Drawing;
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
    public void 空にした部品は_下線だけが残り_文字はPDFのどこにも入らない()
    {
        var page = new Page("表", new Grid(PerRow: 2, Ask("dog", "SECRET"))) { Emptied = typeof(Lined) };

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

    private static Part Ask(string question, string lined) => new Column(new Text(question), new Lined(lined));

    private static Column Lines(int count, string text = "-") =>
        new([.. Enumerable.Range(1, count).Select(i => new Text($"{text}{i}"))]);

    private static IReadOnlyList<Sheet> Print(Page page)
    {
        var styles = new StyleSheet<PdfStyle>(new() { FontSize = 10.5f })
            .Set<Lined>(new() { Underline = 0.75f });

        return Sheet.Print(new PdfWriter(styles), new Paper(page));
    }

    private sealed record Lined(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }
}
