using JET.Papers.Parts;

namespace JET.Papers.Rendering;

// 部品の型ごとに見た目を決める。CSS にあたる。
// TStyle は形式が決めるので、PDF と Word で違う項目を持てる
public sealed class StyleSheet<TStyle>(TStyle standard)
    where TStyle : class
{
    private readonly Dictionary<Type, TStyle> styles = [];

    // 用紙全体の見た目。部品ごとに決めなかった項目は、これになる
    public TStyle Standard => standard;

    public StyleSheet<TStyle> Set<TComponent>(TStyle style)
        where TComponent : Component
    {
        styles[typeof(TComponent)] = style;
        return this;
    }

    public TStyle? Find(Component component) => styles.GetValueOrDefault(component.GetType());
}
