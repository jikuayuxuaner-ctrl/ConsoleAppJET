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
}
