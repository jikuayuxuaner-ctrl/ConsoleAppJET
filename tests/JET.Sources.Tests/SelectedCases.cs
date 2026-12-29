namespace JET.Sources.Tests;

// オートマトンから選んだ文章の一覧。1 行目は見出し
internal static class SelectedCases
{
    public static IEnumerable<object[]> Read(string file) =>
        File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Automata", file))
            .Skip(1)
            .Select(line => line.Split('\t').ToArray<object>());
}
