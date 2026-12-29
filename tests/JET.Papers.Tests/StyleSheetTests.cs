using JET.Papers.Parts;
using JET.Papers.Rendering;

namespace JET.Papers.Tests;

[TestClass]
public sealed class StyleSheetTests
{
    [TestMethod]
    public void 継承して一項目だけ変えると_ほかの項目と部品は元のまま残る()
    {
        var large = new Large();

        Assert.AreEqual(new Style(Size: 20, Color: "赤"), large.Find(new Title()));
        Assert.AreEqual(new Style(Size: 8, Color: "灰"), large.Find(new Note()));
        Assert.AreEqual(new Style(Size: 14, Color: "黒"), large.Standard);
    }

    [TestMethod]
    public void 継承したものを_さらに継承できる()
    {
        var blue = new LargeBlue();

        Assert.AreEqual(new Style(Size: 20, Color: "青"), blue.Find(new Title()));
    }

    [TestMethod]
    public void 継承して決め直すと_丸ごと入れ替わる()
    {
        Assert.AreEqual(new Style(Size: 9, Color: "黒"), new Replaced().Find(new Title()));
    }

    [TestMethod]
    public void 見た目を決めていない部品は_変えようとすると止まる()
    {
        var error = Assert.ThrowsExactly<InvalidOperationException>(() => new Mistaken());

        StringAssert.Contains(error.Message, nameof(Unknown));
    }

    private sealed record Style(int Size, string Color);

    private class Base : StyleSheet<Style>
    {
        public Base()
            : base(standard: new(Size: 10, Color: "黒"))
        {
            Set<Title>(new(Size: 12, Color: "赤"));
            Set<Note>(new(Size: 8, Color: "灰"));
        }
    }

    private class Large : Base
    {
        public Large()
        {
            Standard = Standard with { Size = 14 };
            Change<Title>(style => style with { Size = 20 });
        }
    }

    private sealed class LargeBlue : Large
    {
        public LargeBlue() => Change<Title>(style => style with { Color = "青" });
    }

    private sealed class Replaced : Base
    {
        public Replaced() => Set<Title>(new(Size: 9, Color: "黒"));
    }

    private sealed class Mistaken : Base
    {
        public Mistaken() => Change<Unknown>(style => style with { Size = 1 });
    }

    private sealed record Title : Component
    {
        public override Part Build() => new Text("");
    }

    private sealed record Note : Component
    {
        public override Part Build() => new Text("");
    }

    private sealed record Unknown : Component
    {
        public override Part Build() => new Text("");
    }
}
