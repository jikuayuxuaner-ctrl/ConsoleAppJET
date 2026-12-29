using JET.Papers;
using JET.Papers.Rendering;

namespace JET.Quizzes.Tests;

// 用紙を、上から順に読める文字にする。部品の組み立て方が変わっても、読める中身が同じならテストは通る
internal sealed class PlainText() : PartRenderer<string, string>(new NoStyles())
{
    public static IReadOnlyList<string> Read(Quiz quiz) =>
        [.. quiz.ToPaper().Pages.Select(page => new PlainText().RenderContent(page))];

    public static IReadOnlyList<string?> ReadFooters(Quiz quiz) =>
        [.. quiz.ToPaper().Pages.Select(page => new PlainText().RenderFooter(page))];

    protected override string RenderText(string text) => text;

    protected override string RenderLabeled(string label, string body) => $"{label} {body}";

    protected override string RenderColumn(IReadOnlyList<string> children) => string.Join("\n", children);

    protected override string RenderGrid(int perRow, bool maySplit, IReadOnlyList<string> children) => string.Join("\n", children);

    protected override string Decorate(string rendered, string style) => rendered;

    private sealed class NoStyles() : StyleSheet<string>(standard: "");
}
