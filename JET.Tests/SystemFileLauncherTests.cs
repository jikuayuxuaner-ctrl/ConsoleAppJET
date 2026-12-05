using ConsoleAppJET;

namespace JET.Tests;

[TestClass]
public class SystemFileLauncherTests
{
    [TestMethod]
    public void CreateOpenStartInfo_ReturnsPlatformAppropriateConfig()
    {
        const string samplePath = "/tmp/sample preview.pdf";

        var startInfo = SystemFileLauncher.CreateOpenStartInfo(samplePath);

        if (OperatingSystem.IsWindows())
        {
            Assert.IsTrue(startInfo.UseShellExecute);
            Assert.AreEqual(samplePath, startInfo.FileName);
        }
        else if (OperatingSystem.IsMacOS())
        {
            Assert.IsFalse(startInfo.UseShellExecute);
            Assert.AreEqual("open", startInfo.FileName);
            CollectionAssert.AreEqual(new[] { samplePath }, startInfo.ArgumentList.ToList());
        }
        else
        {
            Assert.IsFalse(startInfo.UseShellExecute);
            Assert.AreEqual("xdg-open", startInfo.FileName);
            CollectionAssert.AreEqual(new[] { samplePath }, startInfo.ArgumentList.ToList());
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public void CreateOpenStartInfo_EmptyPath_ThrowsArgumentException(string path)
    {
        Assert.ThrowsExactly<ArgumentException>(() =>
            SystemFileLauncher.CreateOpenStartInfo(path));
    }
}
