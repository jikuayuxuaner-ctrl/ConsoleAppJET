using JET.Formats.Docx;
using JET.Formats.Pdf;
using JET.Papers;
using JET.Papers.Parts;
using JET.Quizzes;
using JET.Quizzes.Styles;

namespace JET.Formats.Tests;

// どの形式で書いても守ること。形式を足したら、Formats に 1 行加える
[TestClass]
public sealed class QuizWriterTests
{
    private static IEnumerable<object[]> Formats =>
    [
        ["PDF", (Paper paper) => Sheet.Print(new PdfWriter(new QuizPdfStyles()), paper).Select(sheet => sheet.Text)],
        ["Word", (Paper paper) => DocxSheet.Print(new DocxWriter(new QuizDocxStyles()), paper).Select(sheet => sheet.Text)],
    ];

    [TestMethod]
    [DynamicData(nameof(Formats))]
    public void すべての設問が載り_正解は解答用紙にだけ載る(string format, Func<Paper, IEnumerable<string>> print)
    {
        var sheets = Print(print, new Quiz("第1回", new QuizPage(
            new Section("和訳", PerRow: 2, Ask("apple", "りんご"), Ask("dog", "犬")),
            new Section("英訳", PerRow: 2, Ask("本", "book")))));

        Assert.HasCount(2, sheets);
        foreach (string question in new[] { "第1回", "名前", "/3", "【和訳】", "apple", "dog", "【英訳】", "本" })
            Assert.IsTrue(sheets.All(sheet => sheet.Contains(question)), $"{format}: {question}");
        foreach (string answer in new[] { "りんご", "犬", "book" })
        {
            Assert.DoesNotContain(answer, sheets[0], format);
            Assert.Contains(answer, sheets[1], format);
        }
    }

    [TestMethod]
    [DynamicData(nameof(Formats))]
    public void 和訳だけでも_書き出せる(string format, Func<Paper, IEnumerable<string>> print)
    {
        var sheets = Print(print, new Quiz("第1回", new QuizPage(new Section("和訳", PerRow: 2, Ask("apple", "りんご")))));

        Assert.HasCount(2, sheets, format);
        Assert.IsTrue(sheets.All(sheet => sheet.Contains("1.apple")), format);
    }

    [TestMethod]
    [DynamicData(nameof(Formats))]
    public void 新しい科目の部品を足しても_形式と見た目を変えずに書き出せる(string format, Func<Paper, IEnumerable<string>> print)
    {
        var choice = new Choice("「吾輩」の名前は？", "CORRECT", "ある", "まだ無い");

        var sheets = Print(print, new Quiz("国語", new QuizPage(new Section("読解", PerRow: 1, choice))));

        Assert.IsTrue(sheets.All(sheet => sheet.Contains("1.「吾輩」の名前は?") && sheet.Contains("ア.ある") && sheet.Contains("イ.まだ無い")), format);
        Assert.DoesNotContain("CORRECT", sheets[0], format);
        Assert.Contains("CORRECT", sheets[1], format);
    }

    private static List<string> Print(Func<Paper, IEnumerable<string>> print, Quiz quiz) => [.. print(quiz.ToPaper())];

    private static Part Ask(string question, string answer) => new Column(new Question(question), new Answer(answer));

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
