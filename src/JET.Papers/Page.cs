using System.Collections.Immutable;
using JET.Papers.Parts;

namespace JET.Papers;

// 新しい紙から始まるまとまり。長ければ、2 枚以上の紙にあふれる
public sealed record Page(string Name, Part Content)
{
    // あふれた紙にも、同じものが付く
    public Part? Footer { get; init; }

    private ImmutableHashSet<Type> HiddenParts { get; init; } = [];

    // この種類の部品の文字を隠した、新しいページを返す。場所と、下線などの見た目は残る。
    // 続けて呼べば、どちらも隠れる
    public Page Hide<TComponent>()
        where TComponent : Component =>
        this with { HiddenParts = HiddenParts.Add(typeof(TComponent)) };

    public bool Hides(Component component) => HiddenParts.Contains(component.GetType());
}
