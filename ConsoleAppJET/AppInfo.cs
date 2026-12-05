using System.Reflection;

namespace ConsoleAppJET;

public sealed record VersionHistoryEntry(string Version, string UpdatedDate);

public static class AppInfo
{
    public static IReadOnlyList<string> LatestUpdateNotes { get; } =
    [
        "PDF・Word出力を1枚あたり最大20問の小テスト形式（タイトル・名前/点数欄・解答欄・赤字模範解答）に刷新しました。",
        "出力前にテストのタイトルを任意で設定できるようにしました。",
        "PDFとWordのレイアウトを統一し、左右の高さ揃えおよび横書き番号順（左→右）に対応しました。",
        "プレビュー画面の縦サイズをコンパクトに調整しました。",
        "複数ページ時の続き見出し表記を【和訳(続)】【英訳(続)】に変更しました。",
        "Informations画面に「Update Info」「Past Version」を追加しました。",
    ];

    public static IReadOnlyList<VersionHistoryEntry> PastVersionHistory { get; } =
    [
        new("0.0.5", "2026-12-06"),
        new("0.0.4", "2026-12-06"),
        new("0.0.3", "2026-12-06"),
        new("0.0.2", "2026-12-05"),
        new("0.0.1", "2026-12-05"),
        new("0.0.0", "2026-12-01"),
    ];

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

    public static IReadOnlyList<VersionHistoryEntry> GetDetailedHistory(
        string currentVersion,
        string currentBuildDate,
        IReadOnlyList<VersionHistoryEntry>? pastHistory = null)
    {
        var history = pastHistory ?? PastVersionHistory;
        var entries = new List<VersionHistoryEntry>(history.Count + 1);

        if (!string.IsNullOrWhiteSpace(currentVersion)
            && !history.Any(h => string.Equals(h.Version, currentVersion, StringComparison.OrdinalIgnoreCase)))
        {
            entries.Add(new VersionHistoryEntry(currentVersion, currentBuildDate));
        }

        entries.AddRange(history);
        return entries;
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
}
