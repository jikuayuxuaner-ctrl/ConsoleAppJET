using JET.Formats.Pdf;
using JET.Papers.Parts;
using JET.Quizzes;
using JET.Quizzes.Parts;
using JET.Quizzes.Styles;

namespace JET.Formats.Tests;

// 小テストを、実際の見た目で PDF にして確かめる
[TestClass]
public sealed class QuizPdfTests
{
    private const string Long = "a very long English expression that certainly wraps onto the second line";

    [TestMethod]
    public void すべての設問が載り_正解は解答用紙にだけ載る()
    {
        var sheets = Print(new Quiz("第1回", new QuizPage(
            new Section("和訳", PerRow: 2, Ask("apple", "りんご"), Ask("dog", "犬")),
            new Section("英訳", PerRow: 2, Ask("本", "book")))));

        Assert.HasCount(2, sheets);
        foreach (string question in new[] { "第1回", "名前", "/ 3", "【和訳】", "apple", "dog", "【英訳】", "本" })
            Assert.IsTrue(sheets.All(sheet => sheet.Has(question)), question);
        foreach (string answer in new[] { "りんご", "犬", "book" })
        {
            Assert.IsFalse(sheets[0].Has(answer), answer);
            Assert.IsTrue(sheets[1].Has(answer), answer);
        }
    }

    [TestMethod]
    public void 和訳9問と英訳11問が_問題用紙と解答用紙の1枚ずつに収まる()
    {
        // どちらも奇数で、行が最も多くなる組み合わせ
        var sheets = Print(new Quiz("第1回", new QuizPage(Words("和訳", 9), Words("英訳", 11))));

        Assert.HasCount(2, sheets);
    }

    [TestMethod]
    public void 長い設問で紙があふれても_同じ番号が付く()
    {
        var longer = new Section("和訳", PerRow: 2,
            [.. Enumerable.Range(1, 20).Select(i => Ask($"{Long} {Long} {i}", "x"))]);

        var sheets = Print(new Quiz("第1回", new QuizPage(longer), new QuizPage(Words("英訳", 1))));

        CollectionAssert.AreEqual(
            new[] { "1/2", "1/2", "2/2", "1/2", "1/2", "2/2" },
            sheets.Select(sheet => sheet.Footer).ToList());
    }

    [TestMethod]
    public void 紙の終わりがどこに来ても_大問の見出しは最初の設問と離れない()
    {
        for (int lines = 20; lines <= 55; lines++)
        {
            var filler = new Column([.. Enumerable.Range(1, lines).Select(_ => new Text("-"))]);
            var sheets = Print(new Quiz("第1回", new QuizPage(
                new Section("前", PerRow: 1, filler) { MaySplit = true },
                new Section("後", PerRow: 2, Ask("QL", "AL"), Ask("QR", "AR")))));

            // 正解が載るのは解答用紙だけなので、見るのは解答用紙になる
            Assert.IsTrue(
                sheets.Any(sheet => new[] { "【後】", "QL", "QR", "AL", "AR" }.All(sheet.Has)),
                $"{lines} 行のとき、2 枚に分かれた");
        }
    }

    [TestMethod]
    public void 新しい科目の部品を足しても_形式と見た目を変えずに刷れる()
    {
        var choice = new Choice("「吾輩」の名前は？", "イ", "ある", "まだ無い");

        var sheets = Print(new Quiz("国語", new QuizPage(new Section("読解", PerRow: 1, choice))));

        Assert.IsTrue(sheets.All(sheet => sheet.Has("1.「吾輩」の名前は?") && sheet.Has("ア. ある") && sheet.Has("イ. まだ無い")));
    }

    private static Part Ask(string question, string answer) => new Column(new Question(question), new Answer(answer));

    private static Section Words(string heading, int count) =>
        new(heading, PerRow: 2, [.. Enumerable.Range(1, count).Select(i => Ask($"word{i}", $"単語{i}"))]);

    private static IReadOnlyList<Sheet> Print(Quiz quiz) =>
        Sheet.Print(new PdfWriter(QuizPdfStyles.Create()), quiz.ToPaper());

    private sealed record Choice(string Ask, string Correct, params IReadOnlyList<string> Options) : Component
    {
        public override Part Build() => new Column(
        [
            new Question(Ask),
            .. Options.Select((option, index) => new Text($"{"アイウエ"[index]}. {option}")),
            new Answer(Correct),
        ]);
    }
}
