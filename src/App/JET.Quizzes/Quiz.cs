using JET.Papers;
using JET.Papers.Parts;

namespace JET.Quizzes;

// 小テスト 1 回分。1 問 1 点
public sealed record Quiz(string Title, params IReadOnlyList<QuizPage> Pages)
{
    private int Points => Pages.Sum(page => page.Sections.Sum(section => section.Problems.Count));

    // 問題用紙をすべて出してから、解答用紙を出す
    public Paper ToPaper() => new(
    [
        .. Sheets("問題用紙", Title).Select(page => page.Hide<Answer>()),
        .. Sheets("解答用紙", $"{Title}（解答）"),
    ]);

    // 2 枚以上あるときだけ、番号を付ける
    private IEnumerable<Page> Sheets(string kind, string title)
    {
        var sheets = Pages.Select(page => Sheet(kind, title, page));

        return Pages.Count > 1
            ? sheets.Select((sheet, index) => Number(sheet, $"{index + 1} / {Pages.Count}"))
            : sheets;
    }

    private Page Sheet(string kind, string title, QuizPage page) =>
        new(kind,
            new Column(
                new QuizTitle(title),
                new NameAndScore(Points),
                new Column(page.Sections)));

    // 呼び名と紙の下の両方に、同じ番号を付ける
    private static Page Number(Page sheet, string number) =>
        sheet with { Name = $"{sheet.Name} {number}", Footer = new PageNumber(number) };
}

// 科目が「ここまでで 1 枚」と決めたまとまり
public sealed record QuizPage(params IReadOnlyList<Section> Sections);
