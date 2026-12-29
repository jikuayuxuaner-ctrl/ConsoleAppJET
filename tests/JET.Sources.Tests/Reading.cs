using JET.Sources.Notations;

namespace JET.Sources.Tests;

// 読んだ結果を、比べやすい文字にする。
// 文字は [ ] で囲み、行の中の行は半角 4 文字分ずつ下げる
internal static class Reading
{
    public static string Draw(this Source source) => Draw(source.Lines, depth: 0);

    public static bool Accepts(this Each notation, string text)
    {
        try
        {
            notation.Read(text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string Draw(IEnumerable<Line> lines, int depth) => string.Concat(lines.Select(line =>
        $"{new string(' ', depth * 4)}{string.Concat(line.Texts.Select(text => $"[{text}]"))}\n{Draw(line.Inside, depth + 1)}"));
}
