using JET.Formats.Docx;
using JET.Papers.Rendering;

namespace JET.Quizzes.Styles;

// 小テストの、Word での見た目。
// 游ゴシックは行が高いので、PDF より余白を小さくする
public class QuizDocxStyles : StyleSheet<DocxStyle>
{
    private const string Gray = "#666666";

    public QuizDocxStyles()
        : base(standard: new() { FontSize = 10.5f })
    {
        Set<QuizTitle>(new() { FontSize = 17, Bold = true });
        Set<NameAndScore>(new() { Align = Align.Right, Underline = 0.75f, UnderlineColor = Gray, Below = 8 });
        Set<SectionHeading>(new() { FontSize = 11, Bold = true, Below = 4, KeepWithNext = true });
        Set<Answer>(new() { Color = "#CC0000", Underline = 0.75f, UnderlineColor = Gray, Below = 12 });
        Set<PageNumber>(new() { FontSize = 10, Color = "#555555", Align = Align.Center });
    }
}
