using JET.Sources.Notations;

namespace JET.Sources.Tests;

// ■ 字下げのオートマトン（スタックつき。プッシュダウンオートマトン）
//
//     深くなった ─→ 深さを積む   ＝ 開く
//     浅くなった ─→ 深さを下ろす ＝ 閉じる
//     同じ深さ   ─→ 次の行
//
// 何段でも深くできるので、「今どの状態か」だけでは足りない。
// どの深さを開いているかを、積み重ねて覚えておく。これがスタック。
//
// 決まりは一つだけ。「行は、自分より浅い、すぐ上の行の中に入る」
[TestClass]
public sealed class OutlineTests
{
    private static readonly Each Notation = new Outline(new SplitBy(",", new Text()));

    [TestMethod]
    public void 字下げしたメモは_見出しの中に単語が入り_単語の中に意味が入る()
    {
        const string memo =
            """
            Lesson 1
                apple,りんご
                run
                    走る
                    経営する
            Lesson 2
                dog,犬
            """;

        Assert.AreEqual(
            """
            [Lesson 1]
                [apple][りんご]
                [run]
                    [走る]
                    [経営する]
            [Lesson 2]
                [dog][犬]

            """,
            Notation.Read(memo).Draw());
    }

    [TestMethod]
    public void 字下げがなければ_行を並べただけのものとして読む()
    {
        Assert.AreEqual("[apple][りんご]\n[dog][犬]\n", Notation.Read("apple,りんご\ndog,犬").Draw());
    }

    [TestMethod]
    [DataRow(" ", DisplayName = "半角の空白")]
    [DataRow("\t", DisplayName = "タブ")]
    [DataRow("\u3000", DisplayName = "全角の空白")]
    public void どの空白で字下げしても_同じように読む(string space)
    {
        Assert.AreEqual("[a]\n    [b]\n        [c]\n[d]\n", Notation.Read($"a\n{space}b\n{space}{space}c\nd").Draw());
    }

    [TestMethod]
    public void タブ1つは半角4つ分_全角の空白1つは半角2つ分の深さになる()
    {
        Assert.AreEqual("[a]\n    [b]\n    [c]\n    [d]\n", Notation.Read("a\n\tb\n    c\n\u3000\u3000d").Draw());
    }

    [TestMethod]
    public void 空の行をはさんでも_入れ子は切れない()
    {
        Assert.AreEqual("[a]\n    [b]\n    [c]\n", Notation.Read("a\n\n  b\n\n  c\n").Draw());
    }

    [TestMethod]
    public void 一段だけ戻った後に続けた行は_同じところに並ぶ()
    {
        Assert.AreEqual(
            "[Lesson 1]\n    [run]\n        [走る]\n    [dog][犬]\n    [cat][猫]\n",
            Notation.Read("Lesson 1\n  run\n    走る\n  dog,犬\n  cat,猫").Draw());
    }

    [TestMethod]
    public void 字下げの幅がそろっていなくても_自分より浅いすぐ上の行の中に入る()
    {
        Assert.AreEqual(
            "[Lesson 1]\n    [apple]\n    [run]\n        [走る]\n",
            Notation.Read("Lesson 1\n      apple\n  run\n    走る").Draw());
    }

    [TestMethod]
    public void 最初の行が字下げしてあっても_次の浅い行はその中に入らない()
    {
        Assert.AreEqual("[apple]\n[dog]\n    [犬]\n", Notation.Read("    apple\ndog\n    犬").Draw());
    }

    [TestMethod]
    public void 何段でも深くでき_一度に一番外まで戻れる()
    {
        Assert.AreEqual(
            "[a]\n    [b]\n        [c]\n            [d]\n                [e]\n[f]\n",
            Notation.Read("a\n b\n  c\n   d\n    e\nf").Draw());
    }

    [TestMethod]
    public void 囲みと字下げを混ぜても_同じ単語の中に入る()
    {
        var mixed = new Outline(
            new SplitBy(",",
                new OneOf(
                    new Enclosed(Open: "[", Close: "]", new Each(",", new Text())),
                    new Text())));

        Assert.AreEqual("[run]\n    [走る]\n    [経営する]\n", mixed.Read("run,[走る]\n  経営する").Draw());
    }

    [TestMethod]
    public void 字下げしたメモの誤りも_元のファイルの行番号で知らせる()
    {
        var enclosed = new Outline(new Enclosed(Open: "[", Close: "]", new Each(",", new Text())));

        var error = Assert.ThrowsExactly<FormatException>(() => enclosed.Read("[a]\n\n    [b]\n    [c\n[d]"));

        Assert.AreEqual("4 行目: 「]」がありません", error.Message);
    }

    [TestMethod]
    public void 字下げの印に使う文字が_文章に混ざっていたら断る()
    {
        var error = Assert.ThrowsExactly<FormatException>(() => Notation.Read("a\nb\u0001c"));

        Assert.AreEqual("2 行目: 文章に使えない文字があります", error.Message);
    }
}
