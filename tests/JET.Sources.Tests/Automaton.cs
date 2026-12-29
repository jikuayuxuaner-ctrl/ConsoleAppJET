namespace JET.Sources.Tests;

// 有限オートマトン。「今の状態」と「来た文字」だけで、次の状態を決める。
// 表にない動きは誤り。読み終えたときに、終わってよい状態にいれば正しい文章。
//
// 本体のコードを使わずに正しさを決めるので、本体と答え合わせができる
internal sealed class Automaton(
    string start,
    IReadOnlyList<string> goals,
    IReadOnlyDictionary<(string State, char Next), string> moves)
{
    public bool Accepts(string text)
    {
        var state = start;
        foreach (var next in text)
        {
            if (!moves.TryGetValue((state, next), out var moved))
                return false;

            state = moved;
        }

        return goals.Contains(state);
    }

    // その文字だけで作れる文章を、短いほうから全部
    public static IEnumerable<string> EveryText(string letters, int longest)
    {
        IReadOnlyList<string> texts = [""];
        for (var length = 0; length <= longest; length++)
        {
            foreach (var text in texts)
                yield return text;

            texts = [.. texts.SelectMany(text => letters.Select(letter => text + letter))];
        }
    }
}
