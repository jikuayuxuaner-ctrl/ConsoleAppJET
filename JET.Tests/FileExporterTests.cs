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
    public void ExportWord_WritesQuestionsAnswersAndPageBreak()
    {
        // Arrange
        var etoj = new List<QQ>
        {
            new("apple", "りんご"),
            new("book", "本"),
        };
        var jtoe = new List<QQ>
        {
            new("学校", "school"),
        };
        string path = Path.Combine(_tempDir, "test.docx");

        // Act
        FileExporter.ExportWord(etoj, jtoe, path);

        // Assert
        Assert.IsTrue(File.Exists(path));

        using var doc = WordprocessingDocument.Open(path, isEditable: false);
        var body = doc.MainDocumentPart?.Document?.Body;
        Assert.IsNotNull(body);

        var texts = body.Elements<Paragraph>()
            .Select(p => p.InnerText)
            .Where(t => !string.IsNullOrEmpty(t))
            .ToList();

        CollectionAssert.AreEqual(
            new[]
            {
                "英単語テスト",
                "【和訳】",
                "1. apple",
                "2. book",
                "【英訳】",
                "1. 学校",
                "【和訳解答】",
                "1. りんご",
                "2. 本",
                "【英訳解答】",
                "1. school",
            },
            texts);

        bool hasPageBreak = body.Descendants<Break>()
            .Any(b => b.Type?.Value == BreakValues.Page);
        Assert.IsTrue(hasPageBreak);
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
        // Arrange
        var etoj = new List<QQ> { new("apple", "りんご") };
        var jtoe = new List<QQ> { new("学校", "school") };
        string path = Path.Combine(_tempDir, "test.pdf");

        // Act
        FileExporter.ExportPdf(etoj, jtoe, path);

        // Assert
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
    public void RenderPdfPreviewImages_ReturnsValidPngPages()
    {
        var etoj = new List<QQ> { new("apple", "りんご") };
        var jtoe = new List<QQ> { new("学校", "school") };

        var pages = FileExporter.RenderPdfPreviewImages(etoj, jtoe, rasterDpi: 72);

        Assert.AreEqual(2, pages.Count);
        byte[] pngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
        foreach (byte[] page in pages)
        {
            Assert.IsGreaterThan(pngSignature.Length, page.Length);
            CollectionAssert.AreEqual(pngSignature, page[..pngSignature.Length]);
        }
    }

    [TestMethod]
    public void RenderPdfPreviewImages_ManyQuestions_GeneratesMoreThanTwoPages()
    {
        var etoj = Enumerable.Range(1, 50)
            .Select(i => new QQ($"word{i}", $"単語{i}"))
            .ToList();
        var jtoe = new List<QQ> { new("学校", "school") };

        var pages = FileExporter.RenderPdfPreviewImages(etoj, jtoe, rasterDpi: 72);

        Assert.IsGreaterThan(2, pages.Count);
    }

    [TestMethod]
    public void BuildWordPreview_BuildsExpectedQuestionAndAnswerPages()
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

        WordPreviewDocument preview = FileExporter.BuildWordPreview(etoj, jtoe);

        CollectionAssert.AreEqual(
            new[]
            {
                new WordPreviewParagraph("英単語テスト", PreviewParagraphKind.Title),
                new WordPreviewParagraph("【和訳】", PreviewParagraphKind.Heading),
                new WordPreviewParagraph("1. apple", PreviewParagraphKind.Item),
                new WordPreviewParagraph("2. book", PreviewParagraphKind.Item),
                new WordPreviewParagraph("【英訳】", PreviewParagraphKind.Heading),
                new WordPreviewParagraph("1. 学校", PreviewParagraphKind.Item),
            },
            preview.QuestionPage.ToList());

        CollectionAssert.AreEqual(
            new[]
            {
                new WordPreviewParagraph("【和訳解答】", PreviewParagraphKind.Heading),
                new WordPreviewParagraph("1. りんご", PreviewParagraphKind.Item),
                new WordPreviewParagraph("2. 本", PreviewParagraphKind.Item),
                new WordPreviewParagraph("【英訳解答】", PreviewParagraphKind.Heading),
                new WordPreviewParagraph("1. school", PreviewParagraphKind.Item),
            },
            preview.AnswerPage.ToList());
    }
}
