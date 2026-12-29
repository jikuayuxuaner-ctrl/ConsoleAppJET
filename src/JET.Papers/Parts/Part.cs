namespace JET.Papers.Parts;

// 用紙に置ける部品。形式が描き方を知らない部品を作れないよう、外からは直接継承できない。
// 自作の部品は Component で作る
public abstract record Part
{
    private protected Part()
    {
    }
}
