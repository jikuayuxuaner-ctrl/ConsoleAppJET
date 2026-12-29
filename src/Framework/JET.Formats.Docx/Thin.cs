using DocumentFormat.OpenXml.Wordprocessing;

namespace JET.Formats.Docx;

// 高さがほとんどない段落。Word の決まりで、段落を置かないといけない所に使う
internal static class Thin
{
    public static Paragraph Paragraph() => new(new ParagraphProperties(
        new SpacingBetweenLines { Before = "0", After = "0", Line = "20", LineRule = LineSpacingRuleValues.Exact }));
}
