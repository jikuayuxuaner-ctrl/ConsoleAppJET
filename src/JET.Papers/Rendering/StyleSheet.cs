using JET.Papers.Parts;

namespace JET.Papers.Rendering;

// 部品の種類ごとに見た目を決める。CSS にあたる。
// 継承して作り、見た目を決められるのは、作るときだけ。
// TStyle は形式が決めるので、PDF と Word で違う項目を持てる
public abstract class StyleSheet<TStyle>
    where TStyle : class
{
    private readonly Dictionary<Type, TStyle> styles = [];

    protected StyleSheet(TStyle standard) => Standard = standard;

    // 用紙全体の見た目。部品ごとに決めなかった項目は、これになる
    public TStyle Standard { get; protected set; }

    // この部品の見た目を探す。決めていなければ null
    public TStyle? Find(Component component) => styles.GetValueOrDefault(component.GetType());

    // この種類の部品の見た目を決める。前に決めたものは、丸ごと入れ替わる
    protected void Set<TComponent>(TStyle style)
        where TComponent : Component =>
        styles[typeof(TComponent)] = style;

    // 継承元で決めた見た目の、一部だけを変える
    protected void Change<TComponent>(Func<TStyle, TStyle> change)
        where TComponent : Component
    {
        if (!styles.TryGetValue(typeof(TComponent), out var style))
            throw new InvalidOperationException($"{typeof(TComponent).Name} の見た目は、まだ決めていません。先に Set で決めてください。");

        styles[typeof(TComponent)] = change(style);
    }
}
