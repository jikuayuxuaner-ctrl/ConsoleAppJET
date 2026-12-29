using DocumentFormat.OpenXml.Wordprocessing;
using JET.Sources;

namespace JET.Formats.Docx;

// 表を、結合されたセルをほどきながら、行に直す
internal static class TableLines
{
    public static IEnumerable<Line> Read(Table table)
    {
        // 列ごとの、すぐ上の文字。縦に結合されたセルは、同じ文字が続いているものとして読む
        var above = new Dictionary<int, string>();

        foreach (var row in table.Elements<TableRow>())
        {
            var texts = new List<string>();
            var column = row.TableRowProperties?.GetFirstChild<GridBefore>()?.Val?.Value ?? 0;

            foreach (var cell in row.Elements<TableCell>().Where(cell => !ContinuesFromLeft(cell)))
            {
                var text = ContinuesFromAbove(cell) ? above.GetValueOrDefault(column, "") : CellText.Read(cell);

                texts.Add(text);
                above[column] = text;
                column += cell.TableCellProperties?.GridSpan?.Val?.Value ?? 1;
            }

            if (texts.Any(text => text.Length > 0))
                yield return new Line(texts);
        }
    }

    // 結合の始まりには印があり、続きのセルは印を省いてもよいことになっている
    private static bool ContinuesFromLeft(TableCell cell) =>
        cell.TableCellProperties?.HorizontalMerge is { } merge && merge.Val?.Value != MergedCellValues.Restart;

    private static bool ContinuesFromAbove(TableCell cell) =>
        cell.TableCellProperties?.VerticalMerge is { } merge && merge.Val?.Value != MergedCellValues.Restart;
}
