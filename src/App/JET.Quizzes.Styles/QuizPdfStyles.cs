using JET.Formats.Pdf;
using JET.Papers.Rendering;
using JET.Quizzes.Parts;

namespace JET.Quizzes.Styles;

// 小テストの、PDF での見た目。継承すれば、一部だけを変えた版を作れる
public class QuizPdfStyles : StyleSheet<PdfStyle>
{
    private const string Gray = "#666666";

    public QuizPdfStyles()
        : base(standard: new() { FontSize = 10.5f })
    {
        Set<QuizTitle>(new() { FontSize = 17, Bold = true, Below = 4 });
        Set<NameAndScore>(new() { Align = Align.Right, Underline = 0.75f, UnderlineColor = Gray, UnderlineGap = 2, Below = 8 });
        Set<SectionHeading>(new() { FontSize = 11, Bold = true, Above = 6, Below = 6, KeepWithNext = true });
        Set<Question>(new() { Below = 4 });
        Set<Answer>(new() { Color = "#CC0000", Underline = 0.75f, UnderlineColor = Gray, UnderlineGap = 3, Above = 4, Below = 14 });
        Set<PageNumber>(new() { FontSize = 10, Color = "#555555", Align = Align.Center, Above = 6 });
    }
}
