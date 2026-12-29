using DocumentFormat.OpenXml.Wordprocessing;
using JET.Formats.Docx;
using JET.Quizzes;
using JET.Quizzes.Styles;
using Column = JET.Papers.Parts.Column;
using Part = JET.Papers.Parts.Part;

namespace JET.Formats.Tests;

// 小テストを、実際の見た目で Word の文書にして確かめる
[TestClass]
public sealed class QuizDocxTests
{
    [TestMethod]
    public void 赤字は正解だけで_問題用紙に赤い文字はない()
    {
        var sheets = Print(new Quiz("第1回", new QuizPage(new Section("和訳", PerRow: 2, Ask("apple", "りんご"), Ask("dog", "犬")))));

        Assert.AreEqual("", Red(sheets[0]));
        Assert.AreEqual("りんご犬", Red(sheets[1]));
    }

    [TestMethod]
    public void 大問の見出しは_最初の設問と離れないように頼む()
    {
        var sheets = Print(new Quiz("第1回", new QuizPage(new Section("和訳", PerRow: 2, Ask("apple", "りんご")))));

        Assert.IsTrue(sheets.All(sheet => sheet.Find("【和訳】").ParagraphProperties!.KeepNext is not null));
    }

    [TestMethod]
    public void QuizPageが1つなら番号はなく_2つなら問題用紙と解答用紙のそれぞれに付く()
    {
        var page = new QuizPage(new Section("和訳", PerRow: 2, Ask("apple", "りんご")));

        Assert.AreEqual(",", Footers(new Quiz("第1回", page)));
        Assert.AreEqual("1/2,2/2,1/2,2/2", Footers(new Quiz("第1回", page, page)));

        static string Footers(Quiz quiz) => string.Join(',', Print(quiz).Select(sheet => sheet.Footer));
    }

    private static string Red(DocxSheet sheet) => string.Concat(sheet.Elements
        .SelectMany(element => element.Descendants<Run>())
        .Where(run => run.RunProperties?.Color?.Val?.Value == "CC0000")
        .Select(run => run.InnerText.Trim()));

    private static Part Ask(string question, string answer) => new Column(new Question(question), new Answer(answer));

    private static IReadOnlyList<DocxSheet> Print(Quiz quiz) =>
        DocxSheet.Print(new DocxWriter(new QuizDocxStyles()), quiz.ToPaper());
}
