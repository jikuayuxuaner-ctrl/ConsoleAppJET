using ConsoleAppJET;

namespace JET.Tests;

[TestClass]
public class QuestionGeneratorTests
{
    private static readonly List<(string English, string Japanese)> SampleWords =
    [
        ("apple", "りんご"),
        ("book", "本"),
        ("computer", "コンピュータ"),
        ("school", "学校"),
    ];

    [TestMethod]
    public void Generate_SetsCorrectDirectionForEtoJAndJtoE()
    {
        var (etoj, jtoe) = QuestionGenerator.Generate(SampleWords, eCount: 2, jCount: 2);

        Assert.AreEqual(2, etoj.Count);
        Assert.AreEqual(2, jtoe.Count);

        foreach (var q in etoj)
            Assert.IsTrue(SampleWords.Contains((q.Qt, q.As)));

        foreach (var q in jtoe)
            Assert.IsTrue(SampleWords.Contains((q.As, q.Qt)));
    }

    [TestMethod]
    public void Generate_NoDuplicateWordsAcrossEtoJAndJtoE()
    {
        var (etoj, jtoe) = QuestionGenerator.Generate(SampleWords, eCount: 2, jCount: 2);

        var usedEnglish = etoj.Select(q => q.Qt)
            .Concat(jtoe.Select(q => q.As))
            .ToList();

        Assert.AreEqual(4, usedEnglish.Distinct().Count());
    }

    [TestMethod]
    [DataRow(4, 0)]
    [DataRow(0, 4)]
    [DataRow(1, 0)]
    [DataRow(0, 1)]
    public void Generate_BoundaryCounts_Succeeds(int eCount, int jCount)
    {
        var (etoj, jtoe) = QuestionGenerator.Generate(SampleWords, eCount, jCount);

        Assert.AreEqual(eCount, etoj.Count);
        Assert.AreEqual(jCount, jtoe.Count);
    }

    [TestMethod]
    public void Generate_EmptyWords_ThrowsInvalidOperationException()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            QuestionGenerator.Generate([], eCount: 1, jCount: 0));
    }

    [TestMethod]
    public void Generate_ZeroTotalCount_ThrowsArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            QuestionGenerator.Generate(SampleWords, eCount: 0, jCount: 0));
    }

    [TestMethod]
    public void Generate_TotalCountExceedsWords_ThrowsArgumentOutOfRangeException()
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            QuestionGenerator.Generate(SampleWords, eCount: 3, jCount: 2));
    }

    [TestMethod]
    [DataRow(-1, 1)]
    [DataRow(1, -1)]
    public void Generate_NegativeCount_ThrowsArgumentOutOfRangeException(int eCount, int jCount)
    {
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() =>
            QuestionGenerator.Generate(SampleWords, eCount, jCount));
    }
}
