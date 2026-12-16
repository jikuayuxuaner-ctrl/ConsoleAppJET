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
        Assert.Contains($"JET ver.{AppInfo.Version}", AppInfo.DisplayText);
        Assert.Contains($"Updated: {AppInfo.BuildDate}", AppInfo.DisplayText);
    }

    [TestMethod]
    public void UpdateInfoText_ContainsBulletNotes()
    {
        Assert.IsGreaterThan(0, AppInfo.LatestUpdateNotes.Count);
        Assert.IsFalse(string.IsNullOrWhiteSpace(AppInfo.UpdateInfoText));
        Assert.Contains("・", AppInfo.UpdateInfoText);
    }

    [TestMethod]
    public void GetDetailedHistory_PrependsNewCurrentVersionWithoutDuplicates()
    {
        var past = new List<VersionHistoryEntry>
        {
            new("0.0.5", "2026-12-06"),
            new("0.0.4", "2026-12-06"),
        };

        var withNew = AppInfo.GetDetailedHistory("0.0.6", "2026-12-06", past);
        Assert.AreEqual(3, withNew.Count);
        Assert.AreEqual(new VersionHistoryEntry("0.0.6", "2026-12-06"), withNew[0]);

        var withExisting = AppInfo.GetDetailedHistory("0.0.5", "2026-12-06", past);
        Assert.AreEqual(2, withExisting.Count);
        Assert.AreEqual(new VersionHistoryEntry("0.0.5", "2026-12-06"), withExisting[0]);
    }

    [TestMethod]
    public void ParseVersionHistoryMetadata_NormalizesTagsAndConvertsUtcToJst()
    {
        // 2026-12-07T17:45:06Z は JST で 2026-12-08
        const string raw = "v0.0.7|2026-12-07T17:45:06Z,v0.0.6|2026-12-06T03:15:39+09:00,0.0.5|2026-12-06,invalid";

        var entries = AppInfo.ParseVersionHistoryMetadata(raw);

        Assert.AreEqual(3, entries.Count);
        Assert.AreEqual(new VersionHistoryEntry("0.0.7", "2026-12-08"), entries[0]);
        Assert.AreEqual(new VersionHistoryEntry("0.0.6", "2026-12-06"), entries[1]);
        Assert.AreEqual(new VersionHistoryEntry("0.0.5", "2026-12-06"), entries[2]);
    }

    [TestMethod]
    public void MergeVersionHistory_DeduplicatesAndSortsSemanticallyDescending()
    {
        var merged = AppInfo.MergeVersionHistory(
            [new("0.0.10", "2026-12-17"), new("0.0.8", "2026-12-10")],
            [new("0.0.9", "2026-12-12"), new("0.0.8", "2026-12-09"), new("0.0.2", "2026-12-05")]);

        CollectionAssert.AreEqual(
            new[]
            {
                new VersionHistoryEntry("0.0.10", "2026-12-17"),
                new VersionHistoryEntry("0.0.9", "2026-12-12"),
                new VersionHistoryEntry("0.0.8", "2026-12-10"),
                new VersionHistoryEntry("0.0.2", "2026-12-05"),
            },
            merged.ToList());
    }

    [TestMethod]
    public void DetailedInfoText_ListsCurrentAutoCollectedAndLegacyVersions()
    {
        string text = AppInfo.DetailedInfoText;

        Assert.Contains($"ver.{AppInfo.Version}", text);
        Assert.Contains("ver.0.0.7", text);
        Assert.Contains("ver.0.0.6", text);
        Assert.Contains("ver.0.0.5", text);
        Assert.Contains("ver.0.0.1", text);
        Assert.Contains("ver.0.0.0  (2026-12-01)", text);
    }
}
