using JET.Papers;
using JET.Papers.Parts;
using JET.Quizzes.Parts;

namespace JET.Quizzes;

// 小テスト 1 回分。1 問 1 点
public sealed record Quiz(string Title, params IReadOnlyList<QuizPage> Pages)
{
    private int Points => Pages.Sum(page => page.Sections.Sum(section => section.Problems.Count));

    // 問題用紙をすべて出してから、解答用紙を出す
    public Paper ToPaper() => new(
    [
        .. Sheets("問題用紙", Title, emptied: typeof(Answer)),
        .. Sheets("解答用紙", $"{Title}（解答）", emptied: null),
    ]);

    private IEnumerable<Page> Sheets(string kind, string title, Type? emptied) =>
        Pages.Select((page, index) =>
        {
            string? number = Pages.Count > 1 ? $"{index + 1} / {Pages.Count}" : null;

            return new Page(
                number is null ? kind : $"{kind} {number}",
                new Column([new QuizTitle(title), new NameAndScore(Points), .. page.Sections]))
            {
                Footer = number is null ? null : new PageNumber(number),
                Emptied = emptied,
            };
        });
}
