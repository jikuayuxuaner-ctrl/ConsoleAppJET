using System.Globalization;
using System.Reflection;

namespace ConsoleAppJET;

public sealed record VersionHistoryEntry(string Version, string UpdatedDate);

public static class AppInfo
{
    private static readonly TimeSpan JstOffset = TimeSpan.FromHours(9);

    public static IReadOnlyList<string> LatestUpdateNotes { get; } =
    [
        "複数のWordファイル（およびテキストファイル）を一括選択・追加読み込みし、1つのリストから出題できるようにしました。",
        "英単語が完全一致する重複データについて、後から読み込まれた方を自動除外するようにしました。",
        "Past Versionに過去のリリースバージョン履歴を自動で反映できるようにしました。",
    ];

    // Gitタグ運用開始前の初期リリース履歴
    public static IReadOnlyList<VersionHistoryEntry> LegacyVersionHistory { get; } =
    [
        new("0.0.2", "2026-12-05"),
        new("0.0.1", "2026-12-05"),
        new("0.0.0", "2026-12-01"),
    ];

    // ビルド時にGitタグ等から自動埋め込みされた過去バージョン履歴
    public static IReadOnlyList<VersionHistoryEntry> EmbeddedVersionHistory
    {
        get
        {
            var assembly = typeof(AppInfo).Assembly;
            string? raw = assembly
                .GetCustomAttributes<AssemblyMetadataAttribute>()
                .FirstOrDefault(a => a.Key == "VersionHistory")
                ?.Value;

            return ParseVersionHistoryMetadata(raw);
        }
    }

    public static IReadOnlyList<VersionHistoryEntry> PastVersionHistory =>
        MergeVersionHistory(EmbeddedVersionHistory, LegacyVersionHistory);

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

    public static string UpdateInfoText => FormatUpdateInfoText(LatestUpdateNotes);

    public static string DetailedInfoText =>
        FormatDetailedInfoText(GetDetailedHistory(Version, BuildDate));

    public static IReadOnlyList<VersionHistoryEntry> ParseVersionHistoryMetadata(string? rawMetadata)
    {
        if (string.IsNullOrWhiteSpace(rawMetadata))
            return [];

        var entries = new List<VersionHistoryEntry>();
        string[] tokens = rawMetadata.Split(
            [',', ';', '\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (string token in tokens)
        {
            int sep = token.IndexOf('|');
            if (sep <= 0 || sep >= token.Length - 1)
                continue;

            string version = NormalizeTagVersion(token[..sep]);
            string date = NormalizeDateToJst(token[(sep + 1)..]);

            if (IsValidVersionString(version) && date.Length > 0)
                entries.Add(new VersionHistoryEntry(version, date));
        }

        return entries;
    }

    public static IReadOnlyList<VersionHistoryEntry> GetDetailedHistory(
        string currentVersion,
        string currentBuildDate,
        IReadOnlyList<VersionHistoryEntry>? pastHistory = null)
    {
        var baseHistory = pastHistory ?? PastVersionHistory;
        var currentList = string.IsNullOrWhiteSpace(currentVersion)
            ? Array.Empty<VersionHistoryEntry>()
            : [new VersionHistoryEntry(NormalizeTagVersion(currentVersion), NormalizeDateToJst(currentBuildDate))];

        return MergeVersionHistory(currentList, baseHistory);
    }

    public static IReadOnlyList<VersionHistoryEntry> MergeVersionHistory(
        params IReadOnlyList<VersionHistoryEntry>[] sources)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var merged = new List<VersionHistoryEntry>();

        foreach (var source in sources)
        {
            foreach (var entry in source)
            {
                string version = NormalizeTagVersion(entry.Version);
                if (version.Length == 0 || !seen.Add(version))
                    continue;

                merged.Add(new VersionHistoryEntry(version, NormalizeDateToJst(entry.UpdatedDate)));
            }
        }

        merged.Sort((a, b) => CompareVersionsDescending(a.Version, b.Version));
        return merged;
    }

    public static string FormatUpdateInfoText(IReadOnlyList<string> notes) =>
        string.Join("\n", notes.Select(n => $"・{n}"));

    public static string FormatDetailedInfoText(IReadOnlyList<VersionHistoryEntry> entries) =>
        string.Join("\n", entries.Select(e => $"ver.{e.Version}  ({e.UpdatedDate})"));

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
        $"JET ver.{version}\n\nUpdated: {buildDate}";

    private static bool IsValidVersionString(string version)
    {
        if (string.IsNullOrWhiteSpace(version) || !char.IsAsciiDigit(version[0]))
            return false;

        int dashIndex = version.IndexOf('-');
        string core = dashIndex >= 0 ? version[..dashIndex] : version;
        string[] parts = core.Split('.');
        return parts.Length > 0 && parts.All(p => p.Length > 0 && p.All(char.IsAsciiDigit));
    }

    private static string NormalizeTagVersion(string rawVersion)
    {
        string trimmed = rawVersion.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
            trimmed = trimmed[1..];

        return trimmed.Trim();
    }

    private static string NormalizeDateToJst(string rawDate)
    {
        string trimmed = rawDate.Trim();
        if (trimmed.Length == 0)
            return "unknown";

        // すでに YYYY-MM-DD 形式ならそのまま使う
        if (DateOnly.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return trimmed;

        if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto))
            return dto.ToOffset(JstOffset).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        return trimmed;
    }

    private static int CompareVersionsDescending(string a, string b)
    {
        var (aNums, aPre) = ParseSortableVersion(a);
        var (bNums, bPre) = ParseSortableVersion(b);

        int maxLen = Math.Max(aNums.Length, bNums.Length);
        for (int i = 0; i < maxLen; i++)
        {
            int av = i < aNums.Length ? aNums[i] : 0;
            int bv = i < bNums.Length ? bNums[i] : 0;
            int cmp = bv.CompareTo(av);
            if (cmp != 0)
                return cmp;
        }

        // 同一メジャー.マイナー.パッチなら正式版（プレリリースなし）を先に
        bool aHasPre = !string.IsNullOrEmpty(aPre);
        bool bHasPre = !string.IsNullOrEmpty(bPre);
        if (aHasPre != bHasPre)
            return aHasPre ? 1 : -1;

        return string.Compare(bPre, aPre, StringComparison.OrdinalIgnoreCase);
    }

    private static (int[] Numbers, string PreRelease) ParseSortableVersion(string version)
    {
        int dashIndex = version.IndexOf('-');
        string core = dashIndex >= 0 ? version[..dashIndex] : version;
        string pre = dashIndex >= 0 ? version[(dashIndex + 1)..] : string.Empty;

        int[] nums = core.Split('.')
            .Select(part => int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 0)
            .ToArray();

        return (nums, pre);
    }
}
