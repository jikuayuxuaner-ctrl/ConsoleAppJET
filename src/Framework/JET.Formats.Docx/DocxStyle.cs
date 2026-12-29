namespace JET.Formats.Docx;

// Word で決められる見た目。長さの単位は pt。
// 文字の項目は中の部品にも効き、決めなければ外側に従う
public sealed record DocxStyle
{
    public float? FontSize { get; init; }

    public string? Color { get; init; }

    public bool? Bold { get; init; }

    public Align Align { get; init; }

    public float Above { get; init; }

    public float Below { get; init; }

    // 下線の太さ。0 なら引かない
    public float Underline { get; init; }

    public string UnderlineColor { get; init; } = "#000000";

    // 次の部品と、別の紙に分かれないようにする
    public bool KeepWithNext { get; init; }
}
