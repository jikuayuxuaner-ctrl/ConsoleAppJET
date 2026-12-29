using JET.Sources.Notations;

namespace JET.Sources.Tests;

// ■ 区切りのオートマトン（有限オートマトン）
//
//     文字 ──「,」──→ 次の文字
//     文字 ──改行───→ 次の行
//
// 覚えておくことは何もない。印が来るたびに、次へ進むだけで読める。
// どんな文章でも読めるので、誤りになることもない
[TestClass]
public sealed class SplitByTests
{
    private static readonly Each Notation = new EachLine(new SplitBy(",", new Text()));

    [TestMethod]
    public void カンマで区切った単語と意味を_行ごとに読む()
    {
        Assert.AreEqual("[apple][りんご]\n[dog][犬]\n", Notation.Read("apple,りんご\ndog,犬").Draw());
    }

    [TestMethod]
    public void 前後の空白とWindowsの改行は_文字に含めない()
    {
        Assert.AreEqual("[ice cream][アイス]\n[dog][犬]\n", Notation.Read(" ice cream , アイス\u3000\r\ndog,犬\r\n").Draw());
    }

    [TestMethod]
    public void 意味を書き忘れた行も_空の文字として残る()
    {
        Assert.AreEqual("[dog][]\n[][犬]\n", Notation.Read("dog,\n,犬").Draw());
    }

    [TestMethod]
    public void 何も書いていない行は_数えない()
    {
        Assert.AreEqual("[a]\n[b]\n", Notation.Read("\n\na\n  \n,\nb\n").Draw());
    }

    [TestMethod]
    public void 何も書いていないファイルは_行がない()
    {
        Assert.AreEqual("", Notation.Read("").Draw());
    }

    [TestMethod]
    public void 決めていない印は_ただの文字として読む()
    {
        Assert.AreEqual("[run][走る[自動詞]]\n", Notation.Read("run,走る[自動詞]").Draw());
    }

    [TestMethod]
    public void 表計算から貼り付けたタブ区切りで_最後が空でも残る()
    {
        var tabs = new EachLine(new SplitBy("\t", new Text()));

        Assert.AreEqual("[apple][りんご]\n[dog][]\n", tabs.Read("apple\tりんご\ndog\t").Draw());
    }

    [TestMethod]
    public void 二文字以上の印でも_区切れる()
    {
        var arrows = new EachLine(new SplitBy("->", new Text()));

        Assert.AreEqual("[well-known][有名な]\n", arrows.Read("well-known -> 有名な").Draw());
    }

    [TestMethod]
    public void 空の印は_終わらなくなるので断る()
    {
        Assert.ThrowsExactly<ArgumentException>(() => new EachLine(new SplitBy("", new Text())).Read("a"));
    }

    [TestMethod]
    public void 短い文章を全部試しても_行とカンマで単純に分けた結果と同じになる()
    {
        foreach (var text in EveryText("a ,\n", longest: 7))
        {
            var expected = string.Concat(text.Split('\n')
                .Select(row => row.Split(',').Select(cell => cell.Trim()))
                .Where(cells => cells.Any(cell => cell != ""))
                .Select(cells => string.Concat(cells.Select(cell => $"[{cell}]")) + "\n"));

            Assert.AreEqual(expected, Notation.Read(text).Draw(), $"文章: {text}");
        }
    }

    // その文字だけで作れる文章を、短いほうから全部
    private static IEnumerable<string> EveryText(string letters, int longest)
    {
        IReadOnlyList<string> texts = [""];
        for (var length = 0; length <= longest; length++)
        {
            foreach (var text in texts)
                yield return text;

            texts = [.. texts.SelectMany(text => letters.Select(letter => text + letter))];
        }
    }
}
