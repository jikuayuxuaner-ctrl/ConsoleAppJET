using System.Reflection;

namespace ConsoleAppJET;

public static class AppInfo
{
    public static string Version
    {
        get
        {
            var assembly = typeof(AppInfo).Assembly;
            string? informational = assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
                ?.InformationalVersion;

            return FormatVersion(informational, assembly.GetName().Version);
        }
    }

    public static string BuildDate
    {
        get
        {
            var assembly = typeof(AppInfo).Assembly;
            string? buildDate = assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "BuildDate")
                ?.Value;

            return string.IsNullOrWhiteSpace(buildDate) ? "unknown" : buildDate;
        }
    }

    public static string DisplayText => FormatDisplayText(Version, BuildDate);

    public static string FormatVersion(string? informationalVersion, Version? assemblyVersion)
    {
        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            int plusIndex = informationalVersion.IndexOf('+');
            string cleaned = plusIndex >= 0
                ? informationalVersion[..plusIndex]
                : informationalVersion;

            if (!string.IsNullOrWhiteSpace(cleaned))
                return cleaned;
        }

        if (assemblyVersion != null)
            return $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}";

        return "0.0.0";
    }

    public static string FormatDisplayText(string version, string buildDate) =>
        $"JETmaker ver.{version}\n\nUpdated: {buildDate}";
}
