using JET.Papers;
using JET.Papers.Parts;
using JET.Quizzes.Parts;

namespace JET.Quizzes.Tests;

[TestClass]
public sealed class QuizTests
{
    [TestMethod]
    public void 問題用紙がすべて出てから解答用紙が出て_番号はそれぞれ1から始まる()
    {
        var paper = new Quiz("第1回", PageOf(20), PageOf(1)).ToPaper();

        CollectionAssert.AreEqual(
            new[] { "問題用紙 1 / 2", "問題用紙 2 / 2", "解答用紙 1 / 2", "解答用紙 2 / 2" },
            paper.Pages.Select(page => page.Name).ToList());
        CollectionAssert.AreEqual(
            new[] { "1 / 2", "2 / 2", "1 / 2", "2 / 2" },
            paper.Pages.Select(page => ((PageNumber)page.Footer!).Number).ToList());
    }

    [TestMethod]
    public void 一枚だけなら番号は付かない()
    {
        var paper = new Quiz("第1回", PageOf(5)).ToPaper();

        CollectionAssert.AreEqual(new[] { "問題用紙", "解答用紙" }, paper.Pages.Select(page => page.Name).ToList());
        Assert.IsTrue(paper.Pages.All(page => page.Footer is null));
    }

    [TestMethod]
    public void 正解を隠すのは_問題用紙だけ()
    {
        var paper = new Quiz("第1回", PageOf(1)).ToPaper();

        Assert.IsTrue(paper.Pages[0].Hides(new Answer("りんご")));
        Assert.IsFalse(paper.Pages[1].Hides(new Answer("りんご")));
    }

    [TestMethod]
    public void 解答用紙は題名で見分けられる()
    {
        var paper = new Quiz("第1回", PageOf(1)).ToPaper();

        CollectionAssert.AreEqual(
            new[] { "第1回", "第1回（解答）" },
            paper.Pages.Select(page => Find<QuizTitle>(page).Title).ToList());
    }

    [TestMethod]
    public void 点数欄の満点は_すべてのページの設問を合わせた数になる()
    {
        var paper = new Quiz("第1回", PageOf(20), PageOf(1)).ToPaper();

        Assert.IsTrue(paper.Pages.All(page => Find<NameAndScore>(page).Points == 21));
    }

    [TestMethod]
    public void 前のページの続きの大問は_番号も続きから始まる()
    {
        var section = new Section("和訳(続)", PerRow: 2, new Text("u"), new Text("v")) { FirstNumber = 21 };

        var grid = ((Column)section.Build()).Children.OfType<Grid>().Single();

        CollectionAssert.AreEqual(
            new[] { "21.", "22." },
            grid.Children.Cast<Labeled>().Select(problem => problem.Label).ToList());
    }

    private static T Find<T>(Page page) => ((Column)page.Content).Children.OfType<T>().Single();

    private static QuizPage PageOf(int problems) =>
        new(new Section("和訳", PerRow: 2, [.. Enumerable.Range(1, problems).Select(i => new Text($"word{i}"))]));
}
