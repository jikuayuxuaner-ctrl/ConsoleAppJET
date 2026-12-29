using JET.Papers.Rendering;
using JET.Papers.Parts;

namespace JET.Papers.Tests;

[TestClass]
public sealed class PartRendererTests
{
    [TestMethod]
    public void 組み立て部品の中に組み立て部品があっても_基本の部品まで描かれる()
    {
        var part = new Labeled("1.", new Memo("dog", new Secret("犬")));

        Assert.AreEqual("1.:(dog 犬)", Render(new Page("表", part)));
    }

    [TestMethod]
    public void 並べる部品は_1行の数を守って描かれる()
    {
        var part = new Grid(PerRow: 2, new Text("a"), new Text("b"), new Text("c"));

        Assert.AreEqual("[a b / c]", Render(new Page("表", part)));
    }

    [TestMethod]
    public void 見た目を決めた部品だけに_その見た目が付く()
    {
        var styles = new StyleSheet<string>("標準").Set<Secret>("赤");
        var page = new Page("表", new Memo("dog", new Secret("犬")));

        Assert.AreEqual("標準<(dog 赤<犬>)>", new Words(styles).RenderContent(page));
    }

    [TestMethod]
    public void 同じ部品の見た目を決め直すと_後のものになる()
    {
        var styles = new StyleSheet<string>("標準").Set<Secret>("赤").Set<Secret>("青");

        Assert.AreEqual("標準<青<犬>>", new Words(styles).RenderContent(new Page("表", new Secret("犬"))));
    }

    [TestMethod]
    public void 隠した部品は_場所と見た目だけが残り_中の文字は一つも描かれない()
    {
        var styles = new StyleSheet<string>("標準").Set<Secret>("赤");
        var page = new Page("表", new Memo("dog", new Secret("犬")))
        {
            Footer = new Secret("猫"),
        }.Hide<Secret>();

        Assert.AreEqual("標準<(dog 赤<>)>", new Words(styles).RenderContent(page));
        Assert.AreEqual("標準<赤<>>", new Words(styles).RenderFooter(page));
    }

    [TestMethod]
    public void 隠した部品が入れ子でも_中の番号や文字は残らない()
    {
        var page = new Page("表", new Box(new Labeled("ア.", new Column(new Text("x"), new Memo("y", new Text("z"))))))
            .Hide<Box>();

        Assert.AreEqual(":( ( ))", Render(page));
    }

    [TestMethod]
    public void 二種類を続けて隠すと_どちらも隠れ_元のページは変わらない()
    {
        var page = new Page("表", new Column(new Secret("犬"), new Box(new Text("猫")), new Text("鳥")));

        Assert.AreEqual("(  鳥)", Render(page.Hide<Secret>().Hide<Box>()));
        Assert.AreEqual("(犬 猫 鳥)", Render(page));
    }

    [TestMethod]
    public void フッターのないページでは_フッターは描かれない()
    {
        Assert.IsNull(new Words(new("標準")).RenderFooter(new Page("表", new Text("a"))));
    }

    private static string Render(Page page)
    {
        string rendered = new Words(new("標準")).RenderContent(page);
        return rendered["標準<".Length..^1];
    }

    private sealed record Secret(string Value) : Component
    {
        public override Part Build() => new Text(Value);
    }

    private sealed record Memo(string Title, Part Body) : Component
    {
        public override Part Build() => new Column(new Text(Title), Body);
    }

    private sealed record Box(Part Body) : Component
    {
        public override Part Build() => Body;
    }

    // 描いた結果が文字列になる、テスト用の形式
    private sealed class Words(StyleSheet<string> styles) : PartRenderer<string, string>(styles)
    {
        protected override string RenderText(string text) => text;
        protected override string RenderColumn(IReadOnlyList<string> children) => $"({string.Join(" ", children)})";
        protected override string RenderGrid(int perRow, bool maySplit, IReadOnlyList<string> children) =>
            $"[{string.Join(" / ", children.Chunk(perRow).Select(row => string.Join(" ", row)))}]";
        protected override string RenderLabeled(string label, string body) => $"{label}:{body}";
        protected override string Decorate(string rendered, string style) => $"{style}<{rendered}>";
    }
}
