using JET.Papers.Parts;

namespace JET.Papers.Rendering;

// 部品をたどり、型に合う見た目を引いて、形式の描き手に渡す。
// T は「描いた結果」で、形式が選ぶ
public abstract class PartRenderer<T, TStyle>(StyleSheet<TStyle> styles)
    where T : class
    where TStyle : class
{
    // Page ごと受け取るのは、空にする部品の渡し忘れで、正解が出てしまうのを防ぐため
    public T RenderContent(Page page) => Render(page.Content, page);

    public T? RenderFooter(Page page) => page.Footer is null ? null : Render(page.Footer, page);

    private T Render(Part part, Page page) => Decorate(Walk(part, page.Emptied, isEmpty: false), styles.Standard);

    private T Walk(Part part, Type? emptied, bool isEmpty)
    {
        T Next(Part child) => Walk(child, emptied, isEmpty);

        switch (part)
        {
            case Component component:
                isEmpty |= component.GetType() == emptied;
                var rendered = Next(component.Build());
                return styles.Find(component) is { } style ? Decorate(rendered, style) : rendered;

            case Text text:
                return RenderText(isEmpty ? string.Empty : text.Value);

            case Labeled labeled:
                return RenderLabeled(isEmpty ? string.Empty : labeled.Label, Next(labeled.Body));

            case Column column:
                return RenderColumn([.. column.Children.Select(Next)]);

            case Grid grid:
                return RenderGrid(grid.PerRow, grid.MaySplit, [.. grid.Children.Select(Next)]);

            default:
                throw new NotSupportedException($"{part.GetType().Name} の描き方がありません。");
        }
    }

    protected abstract T RenderText(string text);

    protected abstract T RenderLabeled(string label, T body);

    protected abstract T RenderColumn(IReadOnlyList<T> children);

    protected abstract T RenderGrid(int perRow, bool maySplit, IReadOnlyList<T> children);

    // 描いた結果に見た目を付ける。内側の部品で決めた項目を、外側で上書きしない
    protected abstract T Decorate(T rendered, TStyle style);
}
