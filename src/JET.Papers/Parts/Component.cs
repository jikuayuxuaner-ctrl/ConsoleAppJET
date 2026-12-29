namespace JET.Papers.Parts;

// 部品の組み合わせに、名前を付けたもの
public abstract record Component : Part
{
    public abstract Part Build();
}
