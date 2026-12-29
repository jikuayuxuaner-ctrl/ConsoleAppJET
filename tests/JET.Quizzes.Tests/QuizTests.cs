using JET.Papers.Parts;
using JET.Quizzes.Parts;

namespace JET.Quizzes.Tests;

[TestClass]
public sealed class QuizTests
{
    [TestMethod]
    public void 問題用紙がすべて出てから解答用紙が出て_番号はそれぞれ1から始まる()
    {
        var quiz = new Quiz("第1回", PageOf(20), PageOf(1));

        CollectionAssert.AreEqual(
            new[] { "問題用紙 1 / 2", "問題用紙 2 / 2", "解答用紙 1 / 2", "解答用紙 2 / 2" },
            quiz.ToPaper().Pages.Select(page => page.Name).ToList());
        CollectionAssert.AreEqual(
            new[] { "1 / 2", "2 / 2", "1 / 2", "2 / 2" },
            PlainText.ReadFooters(quiz).ToList());
    }

    [TestMethod]
    public void 一枚だけなら番号は付かない()
    {
        var quiz = new Quiz("第1回", PageOf(5));

        CollectionAssert.AreEqual(new[] { "問題用紙", "解答用紙" }, quiz.ToPaper().Pages.Select(page => page.Name).ToList());
        Assert.IsTrue(PlainText.ReadFooters(quiz).All(footer => footer is null));
    }

    [TestMethod]
    public void 正解は_解答用紙にだけ書かれる()
    {
        var sheets = PlainText.Read(new Quiz("第1回", PageOf(1)));

        Assert.IsTrue(sheets.All(sheet => sheet.Contains("word1")));
        Assert.IsFalse(sheets[0].Contains("単語1"));
        Assert.IsTrue(sheets[1].Contains("単語1"));
    }

    [TestMethod]
    public void 解答用紙は題名で見分けられる()
    {
        var sheets = PlainText.Read(new Quiz("第1回", PageOf(1)));

        CollectionAssert.AreEqual(
            new[] { "第1回", "第1回（解答）" },
            sheets.Select(sheet => sheet.Split('\n')[0]).ToList());
    }

    [TestMethod]
    public void 点数欄の満点は_すべてのページの設問を合わせた数になる()
    {
        var sheets = PlainText.Read(new Quiz("第1回", PageOf(20), PageOf(1)));

        Assert.IsTrue(sheets.All(sheet => sheet.Contains("/ 21\n")));
    }

    [TestMethod]
    public void 前のページの続きの大問は_番号も続きから始まる()
    {
        var continued = new Section("和訳(続)", PerRow: 2, new Text("u"), new Text("v")) { FirstNumber = 21 };

        var sheets = PlainText.Read(new Quiz("第1回", new QuizPage(continued)));

        StringAssert.EndsWith(sheets[0], "【和訳(続)】\n21. u\n22. v");
    }

    private static QuizPage PageOf(int problems) =>
        new(new Section("和訳", PerRow: 2,
            [.. Enumerable.Range(1, problems).Select(i => new Column(new Question($"word{i}"), new Answer($"単語{i}")))]));
}
