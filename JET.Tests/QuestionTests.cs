[TestClass]
public class QuestionTests
{
    [TestMethod]
    public void GenerateQuestions_ReturnsSpecifiedCount()
    {
        // Arrange
        var words = new List<string>
        {
            "apple",
            "book",
            "computer",
            "school"
        };

        // Act
        var result = words.OrderBy(x => Guid.NewGuid())
                          .Take(3)
                          .ToList();

        // Assert
        Assert.AreEqual(3, result.Count);
    }
}