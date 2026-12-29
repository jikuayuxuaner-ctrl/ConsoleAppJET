using JET.Formats.Pdf;
using JET.Papers.Parts;
using JET.Quizzes;
using JET.Quizzes.Styles;

namespace JET.Formats.Tests;

// 小テストを、実際の見た目で PDF にして確かめる
[TestClass]
public sealed class QuizPdfTests
{
    [TestMethod]
    public void 正解は赤字で_問題文は黒で刷られる()
    {
        var answers = Print(new Quiz("第1回", new QuizPage(new Section("英訳", PerRow: 2, Ask("water?", "mizu")))))[1];

        Assert.AreEqual("#CC0000", answers.Find("mizu").Color);
        Assert.AreEqual("#000000", answers.Find("water?").Color);
    }

    [TestMethod]
    public void 和訳9問と英訳11問が_問題用紙と解答用紙の1枚ずつに収まる()
    {
        // どちらも奇数で、行が最も多くなる組み合わせ
        var sheets = Print(new Quiz("第1回", new QuizPage(Words("和訳", 9), Words("英訳", 11))));

        Assert.HasCount(2, sheets);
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

    private static Part Ask(string question, string answer) => new Column(new Question(question), new Answer(answer));

    private static Section Words(string heading, int count) =>
        new(heading, PerRow: 2, [.. Enumerable.Range(1, count).Select(i => Ask($"word{i}", $"単語{i}"))]);

    private static IReadOnlyList<Sheet> Print(Quiz quiz) =>
        Sheet.Print(new PdfWriter(new QuizPdfStyles()), quiz.ToPaper());
}
