namespace JET.Sources.Notations;

// 字下げの変わり目に、開く印と閉じる印を書き込む。行は、自分より浅い、すぐ上の行の中に入る
internal static class Indentation
{
    // 文章には出てこない文字を、印に使う
    public const string Deeper = "\u0001";
    public const string Shallower = "\u0002";

    public static string Mark(string text)
    {
        var rows = text.Split('\n');
        var depths = new Stack<int>();
        var last = 0;

        for (var i = 0; i < rows.Length; i++)
        {
            if (rows[i].Contains(Deeper) || rows[i].Contains(Shallower))
                throw new FormatException($"{i + 1} 行目: 文章に使えない文字があります");

            if (string.IsNullOrWhiteSpace(rows[i]))
                continue;

            // 印は、すぐ上の行の終わりに付ける。行の数は変わらないので、行番号はずれない
            rows[last] += Move(depths, DepthOf(rows[i]));
            rows[i] = rows[i].TrimStart();
            last = i;
        }

        rows[last] += string.Concat(Enumerable.Repeat(Shallower, Math.Max(0, depths.Count - 1)));

        return string.Join('\n', rows);
    }

    // 次の行の深さへ移り、そのために要る印を返す
    private static string Move(Stack<int> depths, int next)
    {
        if (depths.Count == 0 || next > depths.Peek())
        {
            depths.Push(next);
            return depths.Count == 1 ? "" : Deeper;
        }

        var marks = "";
        depths.Pop();
        while (depths.Count > 0 && next <= depths.Peek())
        {
            depths.Pop();
            marks += Shallower;
        }

        depths.Push(next);
        return marks;
    }

    // タブは半角 4 文字分、全角の空白は 2 文字分
    private static int DepthOf(string row) =>
        row.TakeWhile(char.IsWhiteSpace).Sum(space => space switch
        {
            '\t' => 4,
            '\u3000' => 2,
            _ => 1,
        });
}
