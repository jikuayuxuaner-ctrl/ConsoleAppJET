namespace JET.Papers;

// 刷るものすべて。Pages の順に刷る
public sealed record Paper(params IReadOnlyList<Page> Pages);
