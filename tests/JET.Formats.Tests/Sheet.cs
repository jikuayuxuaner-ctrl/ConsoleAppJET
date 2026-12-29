using System.Text;
using JET.Papers;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace JET.Formats.Tests;

// 刷り上がった紙 1 枚。Underlines は記入欄の下線の高さ
internal sealed record Sheet(string Text, string Footer, IReadOnlyList<double> Underlines)
{
    public bool Has(string text) => Text.Contains(text.Replace(" ", ""), StringComparison.Ordinal);

    public static IReadOnlyList<Sheet> Print(IWriter writer, Paper paper)
    {
        using var stream = new MemoryStream();
        writer.Write(paper, stream);

        using var document = PdfDocument.Open(stream.ToArray());
        return [.. document.GetPages().Select(Read)];
    }

    private static Sheet Read(UglyToad.PdfPig.Content.Page page)
    {
        var lines = page.Paths
            .Select(path => path.GetBoundingRectangle())
            .Where(box => box is { Height: < 2, Width: > 100 and < 400 })
            .Select(box => box!.Value.Bottom);

        return new Sheet(
            Join(page.Letters),
            Join(page.Letters.Where(letter => letter.StartBaseLine.Y < 60)),
            [.. lines]);
    }

    private static string Join(IEnumerable<Letter> letters) =>
        Unify(string.Concat(letters.Select(letter => letter.Value))).Replace(" ", "");

    // PDF には「犬」が部首の「⽝」として、「長」が「⻑」として入ることがあるので、同じ文字にそろえる
    private static string Unify(string text) =>
        text.Normalize(NormalizationForm.FormKC).Replace('⻑', '長');
}
