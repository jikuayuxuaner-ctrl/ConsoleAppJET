using System.Diagnostics;

namespace ConsoleAppJET;

public static class SystemFileLauncher
{
    public static ProcessStartInfo CreateOpenStartInfo(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("ファイルパスを指定してください。", nameof(filePath));

        if (OperatingSystem.IsWindows())
        {
            return new ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true,
            };
        }

        if (OperatingSystem.IsMacOS())
        {
            var info = new ProcessStartInfo
            {
                FileName = "open",
                UseShellExecute = false,
            };
            info.ArgumentList.Add(filePath);
            return info;
        }

        var linuxInfo = new ProcessStartInfo
        {
            FileName = "xdg-open",
            UseShellExecute = false,
        };
        linuxInfo.ArgumentList.Add(filePath);
        return linuxInfo;
    }

    public static void Open(string filePath)
    {
        Process.Start(CreateOpenStartInfo(filePath));
    }
}
