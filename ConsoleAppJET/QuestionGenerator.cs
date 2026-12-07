namespace ConsoleAppJET;

public static class QuestionGenerator
{
    public static (List<QQ> EtoJ, List<QQ> JtoE) Generate(
        IReadOnlyList<(string English, string Japanese)> words,
        int eCount,
        int jCount,
        Random? random = null)
    {
        if (words.Count == 0)
            throw new InvalidOperationException("ER003:単語ファイル（text / Word）を読み込んでください");

        if (eCount < 0)
            throw new ArgumentOutOfRangeException(nameof(eCount), "出題数は0以上で指定してください。");

        if (jCount < 0)
            throw new ArgumentOutOfRangeException(nameof(jCount), "出題数は0以上で指定してください。");

        int totalCount = eCount + jCount;

        if (totalCount == 0)
            throw new ArgumentOutOfRangeException(nameof(eCount), "ER004:合計出題数を1問以上に設定してください。");

        if (totalCount > words.Count)
            throw new ArgumentOutOfRangeException(nameof(eCount), $"ER005:指定合計出題数が {words.Count} 問を超えています。");

        var rng = random ?? Random.Shared;

        // 単語をランダムに選択（重複なし）
        var selected = words.OrderBy(_ => rng.Next())
                            .Take(totalCount)
                            .ToList();

        var etoj = new List<QQ>(eCount);
        var jtoe = new List<QQ>(jCount);

        for (int i = 0; i < eCount; i++)
            etoj.Add(new QQ(selected[i].English, selected[i].Japanese));

        for (int i = eCount; i < totalCount; i++)
            jtoe.Add(new QQ(selected[i].Japanese, selected[i].English));

        return (etoj, jtoe);
    }
}
