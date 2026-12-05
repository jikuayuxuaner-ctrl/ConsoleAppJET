using ConsoleAppJET;

namespace JET.Tests;

[TestClass]
public class WordParserTests
{
    [TestMethod]
    public void Parse_ValidLines_ReturnsTrimmedPairs()
    {
        const string input = """
            apple,りんご
              book , 本  
            """;

        var result = WordParser.Parse(new StringReader(input));

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(("apple", "りんご"), result[0]);
        Assert.AreEqual(("book", "本"), result[1]);
    }

    [TestMethod]
    public void Parse_SkipsInvalidAndBlankLines()
    {
        const string input = """

               
            no_comma_line
            a,b,c
            apple,
            ,りんご
            school,学校
            """;

        var result = WordParser.Parse(new StringReader(input));

        Assert.AreEqual(1, result.Count);
        Assert.AreEqual(("school", "学校"), result[0]);
    }

    [TestMethod]
    public void Parse_EmptyOrAllInvalid_ReturnsEmptyList()
    {
        const string input = """
            invalid line
            only_english,
            """;

        var result = WordParser.Parse(new StringReader(input));

        Assert.AreEqual(0, result.Count);
    }

    [TestMethod]
    public async Task ParseAsync_ValidAndInvalidLines_MatchesSyncBehavior()
    {
        const string input = """
            apple,りんご
            invalid
              computer , コンピュータ  
            """;

        var result = await WordParser.ParseAsync(new StringReader(input));

        Assert.AreEqual(2, result.Count);
        Assert.AreEqual(("apple", "りんご"), result[0]);
        Assert.AreEqual(("computer", "コンピュータ"), result[1]);
    }
}
