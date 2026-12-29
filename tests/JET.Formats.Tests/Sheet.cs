using System.Text;
using JET.Papers;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace JET.Formats.Tests;

// 刷り上がった紙 1 枚。Underlines は記入欄の下線の高さ
internal sealed record Sheet(string Text, string Footer, IReadOnlyList<double> Underlines, IReadOnlyList<Letter> Letters)
{
    public bool Has(string text) => Text.Contains(text.Replace(" ", ""), StringComparison.Ordinal);

    // 刷られた文字が、どこにどんな見た目であるかを探す。英数字だけを渡す
    public Printed Find(string text)
    {
        int start = string.Concat(Letters.Select(letter => letter.Value[0])).IndexOf(text, StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, start, $"「{text}」が見つからない");

        var (first, last) = (Letters[start], Letters[start + text.Length - 1]);
        var (red, green, blue) = first.Color.ToRGBValues();

        return new Printed(
            first.StartBaseLine.X,
            last.EndBaseLine.X,
            first.StartBaseLine.Y,
            first.PointSize,
            $"#{Hex(red)}{Hex(green)}{Hex(blue)}");

        static string Hex(double value) => ((int)Math.Round(value * 255)).ToString("X2");
    }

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
            [.. lines],
            page.Letters);
    }

    private static string Join(IEnumerable<Letter> letters) =>
        Unify(string.Concat(letters.Select(letter => letter.Value))).Replace(" ", "");

    // PDF には「犬」が部首の「⽝」として、「長」が「⻑」として入ることがあるので、同じ文字にそろえる
    private static string Unify(string text) =>
        text.Normalize(NormalizationForm.FormKC).Replace('⻑', '長');
}

// 刷られた文字の位置と見た目。長さの単位は pt で、位置は紙の左下から測る
internal sealed record Printed(double Left, double Right, double Bottom, double Size, string Color)
{
    public double Width => Right - Left;
}
