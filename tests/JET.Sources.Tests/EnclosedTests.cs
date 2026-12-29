using JET.Sources.Notations;

namespace JET.Sources.Tests;

// ■ 囲みのオートマトン
//
//     外 ──「[」──→ 中 ──「]」──→ 閉じた
//
// 「開いたら、必ず閉じる」を守らせる。次の 4 つは、表に行き先がないので誤りになる
//
//     閉じ忘れ          中のまま、行が終わる
//     開き忘れ          外で「]」が来る
//     二重に開く        中で「[」が来る
//     閉じた後の文字    閉じた後に、区切りなしで文字が来る
//
// 囲みの中に入る深さは、書き方を作るときに決まっている。だから有限オートマトンで足りる
[TestClass]
public sealed class EnclosedTests
{
    // run,[走る,経営する]
    private static readonly Each Notation = new EachLine(
        new SplitBy(",",
            new OneOf(
                new Enclosed(Open: "[", Close: "]",
                    new Each(",", new Text())),
                new Text())));

    private static readonly Automaton Correct = new(
        start: "行頭",
        goals: ["行頭", "区切りの後", "文字", "閉じた"],
        moves: new Dictionary<(string, char), string>
        {
            [("行頭", 'a')] = "文字",
            [("行頭", ',')] = "区切りの後",
            [("行頭", '[')] = "囲みの中",
            [("行頭", '\n')] = "行頭",

            [("区切りの後", 'a')] = "文字",
            [("区切りの後", ',')] = "区切りの後",
            [("区切りの後", '[')] = "囲みの中",
            [("区切りの後", '\n')] = "行頭",

            [("文字", 'a')] = "文字",
            [("文字", ',')] = "区切りの後",
            [("文字", '\n')] = "行頭",

            [("囲みの中", 'a')] = "囲みの中",
            [("囲みの中", ',')] = "囲みの中",
            [("囲みの中", ']')] = "閉じた",

            [("閉じた", ',')] = "区切りの後",
            [("閉じた", '\n')] = "行頭",
        });

    [TestMethod]
    public void 囲んだ意味は_その単語の行の中に入る()
    {
        Assert.AreEqual(
            """
            [run]
                [走る]
                [経営する]
            [dog][犬]

            """,
            Notation.Read("run,[走る, 経営する]\ndog,犬").Draw());
    }

    [TestMethod]
    public void 二段の囲みは_二段に入れ子にした書き方で読める()
    {
        var inner = new Enclosed(Open: "[", Close: "]", new Each(",", new Text()));
        var outer = new Enclosed(Open: "[", Close: "]", new Each(",", new OneOf(inner, new Text())));

        Assert.AreEqual("\n    [a]\n    \n        [b]\n", new EachLine(outer).Read("[a,[b]]").Draw());
    }

    [TestMethod]
    public void 囲みだけの行も_中の行は残る()
    {
        var notation = new EachLine(new Enclosed(Open: "[", Close: "]", new Each(",", new Text())));

        Assert.AreEqual("\n    [走る]\n", notation.Read("[走る]").Draw());
    }

    [TestMethod]
    public void 囲みの中が空なら_中の行はない()
    {
        var numbers = new EachLine(new SplitBy(",",
            new OneOf(new Enclosed(Open: "[", Close: "]", new Each(",", new Matching(@"\d+"))), new Text())));

        Assert.AreEqual("[a]\n", numbers.Read("a,[ ]").Draw());
    }

    [TestMethod]
    [DataRow("dog,犬\nrun,[走る", "2 行目: 「]」がありません", DisplayName = "閉じ忘れ")]
    [DataRow("dog,犬\nrun,走る]", "2 行目: 「]」は、ここには置けません", DisplayName = "開き忘れ")]
    [DataRow("dog,犬\nrun,[走る,[経営する]", "2 行目: 「]」がありません", DisplayName = "二重に開く")]
    [DataRow("dog,犬\nrun,[走る]経営する", "2 行目: 「経営する」の前に、印がありません", DisplayName = "閉じた後の文字")]
    public void 開くと閉じるが合わなければ_行番号と理由を知らせる(string text, string message)
    {
        var error = Assert.ThrowsExactly<FormatException>(() => Notation.Read(text));

        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    public void 短い文章を全部試しても_正しいかどうかがオートマトンと同じになる()
    {
        foreach (var text in Automaton.EveryText("a,[]\n", longest: 7))
            Assert.AreEqual(Correct.Accepts(text), Notation.Accepts(text), $"文章: {text}");
    }
}
