using JET.Papers.Parts;

namespace JET.Papers.Rendering;

// 部品をたどり、型に合う見た目を引いて、形式の描き手に渡す。
// TRendered（描いた結果）と TStyle（見た目）の型は、形式が選ぶ
public abstract class PartRenderer<TRendered, TStyle>(StyleSheet<TStyle> styles)
    where TRendered : class
    where TStyle : class
{
    // Page ごと受け取るのは、空にする部品の渡し忘れで、正解が出てしまうのを防ぐため
    public TRendered RenderContent(Page page) => Render(page.Content, page);

    public TRendered? RenderFooter(Page page) => page.Footer is null ? null : Render(page.Footer, page);

    private TRendered Render(Part part, Page page) => Decorate(Walk(part, page.Emptied, isEmpty: false), styles.Standard);

    private TRendered Walk(Part part, Type? emptied, bool isEmpty)
    {
        TRendered Next(Part child) => Walk(child, emptied, isEmpty);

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

    protected abstract TRendered RenderText(string text);

    protected abstract TRendered RenderLabeled(string label, TRendered body);

    protected abstract TRendered RenderColumn(IReadOnlyList<TRendered> children);

    protected abstract TRendered RenderGrid(int perRow, bool maySplit, IReadOnlyList<TRendered> children);

    // 描いた結果に見た目を付ける。内側の部品で決めた項目を、外側で上書きしない
    protected abstract TRendered Decorate(TRendered rendered, TStyle style);
}
