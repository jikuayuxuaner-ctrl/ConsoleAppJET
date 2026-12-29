using JET.Sources.Notations;

namespace JET.Sources.Tests;

// ■ 正規表現のオートマトン
//
//     文字 ─→ 全体が合う   ─→ ( ) で囲んだところを返す。( ) がなければ、全体を返す
//          └→ 合わない     ─→ OneOf の中なら次の形へ。ほかに形がなければ誤り
//
// 正規表現も、中身はオートマトンである。ここでは、次の印までの文字だけを渡す。
// 印を越えて読めないので、正規表現を書き間違えても、区切りや囲みの形は崩れない
[TestClass]
public sealed class MatchingTests
{
    // 日本語を含む言葉の、直前の空白で分ける
    private const string BeforeJapanese = @"(.+?)\s+(?=\S*[ぁ-んァ-ヶ一-龠々])(.+)";

    [TestMethod]
    [DataRow("apple pie りんごのパイ", "[apple pie][りんごのパイ]", DisplayName = "英語が 2 語")]
    [DataRow("T-shirt Tシャツ", "[T-shirt][Tシャツ]", DisplayName = "意味が英字で始まる")]
    [DataRow("take A for B AをBと間違える", "[take A for B][AをBと間違える]", DisplayName = "英語にも意味にも A と B がある")]
    public void 空白だけで並べた英語と日本語を_分けて返す(string text, string expected)
    {
        Assert.AreEqual(expected + "\n", new EachLine(new Matching(BeforeJapanese)).Read(text).Draw());
    }

    [TestMethod]
    public void 返すところを決めなければ_全体を返す()
    {
        Assert.AreEqual("[2026]\n", new EachLine(new Matching(@"\d+")).Read(" 2026 ").Draw());
    }

    [TestMethod]
    public void 一部だけが合っても_合ったことにしない()
    {
        Assert.IsFalse(new EachLine(new Matching(@"\d+")).Accepts("2026年"));
        Assert.IsFalse(new EachLine(new Matching("a|b")).Accepts("ab"));
    }

    [TestMethod]
    public void 合うかどうかを条件にして_合わなければ次の形で読む()
    {
        var notation = new EachLine(new OneOf(new Matching(BeforeJapanese), new Text()));

        Assert.AreEqual("[apple][りんご]\n[Lesson 1]\n", notation.Read("apple りんご\nLesson 1").Draw());
    }

    [TestMethod]
    public void ほかに読める形がなければ_行番号と合わなかった文字を知らせる()
    {
        var alone = new EachLine(new Matching(@"\d+"));
        var choices = new EachLine(new OneOf(new Matching(@"\d+"), new Matching("[a-z]+")));

        Assert.AreEqual(
            "2 行目: 「犬」は、決めた形に合いません",
            Assert.ThrowsExactly<FormatException>(() => alone.Read("1\n犬")).Message);
        Assert.AreEqual(
            "2 行目: 「犬」は、どの形にも合いません",
            Assert.ThrowsExactly<FormatException>(() => choices.Read("a\n犬")).Message);
    }

    [TestMethod]
    public void 空の行と_ファイルの最後の改行には_形を当てはめない()
    {
        Assert.AreEqual("[1]\n[2]\n", new EachLine(new Matching(@"\d+")).Read("1\n\n2\n").Draw());
    }

    [TestMethod]
    public void 何にでも合う正規表現でも_区切りと行は越えない()
    {
        var notation = new EachLine(new SplitBy(",", new Matching(@"[\s\S]*")));

        Assert.AreEqual("[a][b]\n[c]\n", notation.Read("a,b\nc").Draw());
    }
}
