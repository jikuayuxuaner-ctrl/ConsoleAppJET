using System.Text.RegularExpressions;
using ConsoleAppJET;

namespace JET.Tests;

[TestClass]
public class AppInfoTests
{
    [TestMethod]
    [DataRow("0.0.3+abcdef1234", "0.0.3")]
    [DataRow("1.2.3-beta.1+sha999", "1.2.3-beta.1")]
    [DataRow("2.0.0", "2.0.0")]
    public void FormatVersion_StripsBuildMetadata(string informational, string expected)
    {
        string result = AppInfo.FormatVersion(informational, new Version(9, 9, 9, 0));

        Assert.AreEqual(expected, result);
    }

    [TestMethod]
    public void FormatVersion_FallsBackToAssemblyVersion()
    {
        string result = AppInfo.FormatVersion(null, new Version(1, 4, 2, 0));

        Assert.AreEqual("1.4.2", result);
    }

    [TestMethod]
    public void FormatVersion_ReturnsDefaultWhenBothMissing()
    {
        string result = AppInfo.FormatVersion(null, null);

        Assert.AreEqual("0.0.0", result);
    }

    [TestMethod]
    public void VersionAndBuildDate_ArePopulatedFromAssembly()
    {
        Assert.IsFalse(string.IsNullOrWhiteSpace(AppInfo.Version));
        Assert.IsTrue(Regex.IsMatch(AppInfo.BuildDate, @"^\d{4}-\d{2}-\d{2}$"));
        Assert.Contains($"JETmaker ver.{AppInfo.Version}", AppInfo.DisplayText);
        Assert.Contains($"Updated: {AppInfo.BuildDate}", AppInfo.DisplayText);
    }
}
