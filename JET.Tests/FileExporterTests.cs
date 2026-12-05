using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace JET.Tests;

[TestClass]
public class FileExporterTests
{
    private string _tempDir = null!;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"JET_Tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [TestMethod]
    public void QQ_Constructor_SetsQuestionAndAnswer()
    {
        var qq = new QQ("apple", "りんご");

        Assert.AreEqual("apple", qq.Qt);
        Assert.AreEqual("りんご", qq.As);
    }

    [TestMethod]
    [DataRow("第1回 小テスト", "第1回 小テスト")]
    [DataRow("  期末テスト  ", "期末テスト")]
    [DataRow("", FileExporter.DefaultTitle)]
    [DataRow("   ", FileExporter.DefaultTitle)]
    [DataRow(null, FileExporter.DefaultTitle)]
    public void ResolveTitle_HandlesCustomAndDefaultTitles(string? input, string expected)
    {
        Assert.AreEqual(expected, FileExporter.ResolveTitle(input));
    }

    [TestMethod]
    public void BuildQuizDocument_TwentyQuestions_SinglePageWithoutPageNumbers()
    {
        var etoj = Enumerable.Range(1, 10).Select(i => new QQ($"word{i}", $"単語{i}")).ToList();
        var jtoe = Enumerable.Range(1, 10).Select(i => new QQ($"日本語{i}", $"eng{i}")).ToList();

        QuizDocumentModel model = FileExporter.BuildQuizDocument(etoj, jtoe, "テストA");

        Assert.AreEqual("テストA", model.Title);
        Assert.AreEqual(20, model.TotalQuestions);
        Assert.AreEqual(1, model.Pages.Count);
        Assert.IsFalse(model.ShowPageNumbers);
        Assert.AreEqual(10, model.Pages[0].LeftColumn.Count);
        Assert.AreEqual(10, model.Pages[0].RightColumn.Count);
    }

    [TestMethod]
    public void BuildQuizDocument_TwentyOneQuestions_SplitsToTwoPagesWithPageNumbers()
    {
        var etoj = Enumerable.Range(1, 15).Select(i => new QQ($"word{i}", $"単語{i}")).ToList();
        var jtoe = Enumerable.Range(1, 6).Select(i => new QQ($"日本語{i}", $"eng{i}")).ToList();

        QuizDocumentModel model = FileExporter.BuildQuizDocument(etoj, jtoe);

        Assert.AreEqual(21, model.TotalQuestions);
        Assert.AreEqual(2, model.Pages.Count);
        Assert.IsTrue(model.ShowPageNumbers);

        Assert.AreEqual(10, model.Pages[0].LeftColumn.Count);
        Assert.AreEqual(10, model.Pages[0].RightColumn.Count);
        Assert.AreEqual(1, model.Pages[1].LeftColumn.Count);
        Assert.AreEqual(0, model.Pages[1].RightColumn.Count);
        Assert.IsTrue(model.Pages[1].LeftColumn[0].ShowSectionHeader);
        Assert.AreEqual("【英訳（つづき）】", model.Pages[1].LeftColumn[0].SectionHeaderText);
    }

    [TestMethod]
    public void ExportWord_WritesQuizHeaderRedAnswersAndPageBreak()
    {
        var etoj = new List<QQ>
        {
            new("apple", "りんご"),
            new("book", "本"),
        };
        var jtoe = new List<QQ>
        {
            new("学校", "school"),
        };
        string path = Path.Combine(_tempDir, "quiz.docx");

        FileExporter.ExportWord(etoj, jtoe, path, "第3回 小テスト");

        Assert.IsTrue(File.Exists(path));

        using var doc = WordprocessingDocument.Open(path, isEditable: false);
        var body = doc.MainDocumentPart?.Document?.Body;
        Assert.IsNotNull(body);

        var allTexts = body.Descendants<Paragraph>()
            .Select(p => p.InnerText)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();

        // カスタムタイトル・名前欄・点数欄が含まれること
        Assert.IsTrue(allTexts.Contains("第3回 小テスト"));
        Assert.IsTrue(allTexts.Contains("第3回 小テスト（解答）"));
        Assert.IsTrue(allTexts.Any(t => t.Contains("名前：") && t.Contains("点数：") && t.Contains("/ 3")));

        // 問題文が出力されていること
        Assert.IsTrue(allTexts.Contains("1. apple"));
        Assert.IsTrue(allTexts.Contains("2. book"));
        Assert.IsTrue(allTexts.Contains("1. 学校"));

        // 解答が赤字（CC0000）で出力されていること
        var redAnswerTexts = body.Descendants<Run>()
            .Where(r => r.RunProperties?.Color?.Val?.Value == FileExporter.AnswerRedHex)
            .Select(r => r.InnerText)
            .ToList();

        CollectionAssert.AreEqual(new[] { "りんご", "本", "school" }, redAnswerTexts);

        // 20問以下のため改ページは問題→解答の1回のみ、ページ番号は出力されないこと
        int pageBreaks = body.Descendants<Break>().Count(b => b.Type?.Value == BreakValues.Page);
        Assert.AreEqual(1, pageBreaks);
        Assert.IsFalse(allTexts.Contains("1 / 1"));
    }

    [TestMethod]
    public void ExportWord_OverTwentyQuestions_AddsPageBreaksAndPageNumbers()
    {
        var etoj = Enumerable.Range(1, 21).Select(i => new QQ($"word{i}", $"単語{i}")).ToList();
        var jtoe = new List<QQ>();
        string path = Path.Combine(_tempDir, "quiz_2pages.docx");

        FileExporter.ExportWord(etoj, jtoe, path, "21問テスト");

        using var doc = WordprocessingDocument.Open(path, isEditable: false);
        var body = doc.MainDocumentPart?.Document?.Body;
        Assert.IsNotNull(body);

        var allTexts = body.Descendants<Paragraph>().Select(p => p.InnerText).ToList();

        // 問題2枚 + 解答2枚 = 計4ページ → 改ページは3回
        int pageBreaks = body.Descendants<Break>().Count(b => b.Type?.Value == BreakValues.Page);
        Assert.AreEqual(3, pageBreaks);
        Assert.AreEqual(2, allTexts.Count(t => t == "1 / 2"));
        Assert.AreEqual(2, allTexts.Count(t => t == "2 / 2"));
    }

    [TestMethod]
    public void ExportWord_OneSideEmpty_Succeeds()
    {
        var etoj = new List<QQ> { new("apple", "りんご") };
        var jtoe = new List<QQ>();
        string path = Path.Combine(_tempDir, "etoj_only.docx");

        FileExporter.ExportWord(etoj, jtoe, path);

        Assert.IsTrue(File.Exists(path));
        Assert.IsGreaterThan(0, new FileInfo(path).Length);
    }

    [TestMethod]
    public void ExportPdf_CreatesValidPdfFile()
    {
        var etoj = new List<QQ> { new("apple", "りんご") };
        var jtoe = new List<QQ> { new("学校", "school") };
        string path = Path.Combine(_tempDir, "test.pdf");

        FileExporter.ExportPdf(etoj, jtoe, path, "カスタム小テスト");

        Assert.IsTrue(File.Exists(path));
        byte[] bytes = File.ReadAllBytes(path);
        Assert.IsGreaterThan(5, bytes.Length);
        Assert.AreEqual("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [TestMethod]
    public void ExportPdf_OneSideEmpty_CreatesValidPdfFile()
    {
        var etoj = new List<QQ>();
        var jtoe = new List<QQ> { new("本", "book") };
        string path = Path.Combine(_tempDir, "jtoe_only.pdf");

        FileExporter.ExportPdf(etoj, jtoe, path);

        Assert.IsTrue(File.Exists(path));
        Assert.IsGreaterThan(0, new FileInfo(path).Length);
    }

    [TestMethod]
    public void RenderPdfPreviewImages_TwentyQuestions_FitsOnOneQuestionAndOneAnswerPage()
    {
        var etoj = Enumerable.Range(1, 10).Select(i => new QQ($"word{i}", $"単語{i}")).ToList();
        var jtoe = Enumerable.Range(1, 10).Select(i => new QQ($"日本語{i}", $"english{i}")).ToList();

        var pages = FileExporter.RenderPdfPreviewImages(etoj, jtoe, "20問テスト", rasterDpi: 72);

        // 問題用紙1枚 + 解答用紙1枚 = ちょうど2ページ
        Assert.AreEqual(2, pages.Count);
        byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        foreach (byte[] page in pages)
        {
            Assert.IsGreaterThan(pngSignature.Length, page.Length);
            CollectionAssert.AreEqual(pngSignature, page[..pngSignature.Length]);
        }
    }

    [TestMethod]
    public void RenderPdfPreviewImages_TwentyOneQuestions_GeneratesFourPages()
    {
        var etoj = Enumerable.Range(1, 15).Select(i => new QQ($"word{i}", $"単語{i}")).ToList();
        var jtoe = Enumerable.Range(1, 6).Select(i => new QQ($"日本語{i}", $"english{i}")).ToList();

        var pages = FileExporter.RenderPdfPreviewImages(etoj, jtoe, "21問テスト", rasterDpi: 72);

        // 問題用紙2枚 + 解答用紙2枚 = ちょうど4ページ
        Assert.AreEqual(4, pages.Count);
    }

    [TestMethod]
    public void RenderPdfPreviewImages_FiftyQuestions_GeneratesSixPages()
    {
        var etoj = Enumerable.Range(1, 30).Select(i => new QQ($"word{i}", $"単語{i}")).ToList();
        var jtoe = Enumerable.Range(1, 20).Select(i => new QQ($"日本語{i}", $"english{i}")).ToList();

        var pages = FileExporter.RenderPdfPreviewImages(etoj, jtoe, "50問テスト", rasterDpi: 72);

        // 問題用紙3枚 + 解答用紙3枚 = ちょうど6ページ
        Assert.AreEqual(6, pages.Count);
    }
}
