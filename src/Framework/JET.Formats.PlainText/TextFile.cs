using System.Text;

namespace JET.Formats.PlainText;

// 文字のファイル。文字コードを見分けて、文字にする
internal static class TextFile
{
    private static readonly Encoding Utf8 = Strict(65001);
    private static readonly Encoding Utf16 = Strict(1200);
    private static readonly Encoding Utf16BigEndian = Strict(1201);
    private static readonly Encoding ShiftJis = Strict(932);

    public static string Read(Stream file)
    {
        using var copy = new MemoryStream();
        file.CopyTo(copy);

        return Decode(copy.ToArray()).ReplaceLineEndings("\n");
    }

    // 間違えにくいものから順に調べる
    private static string Decode(byte[] bytes)
    {
        foreach (var encoding in new[] { Utf8, Utf16, Utf16BigEndian })
            if (bytes.AsSpan().StartsWith(encoding.Preamble))
                return TryDecode(bytes[encoding.Preamble.Length..], encoding) ?? throw Unknown();

        if (bytes.Contains((byte)0))
            return TryDecode(bytes, Utf16Of(bytes)) ?? throw Unknown();

        return TryDecode(bytes, Utf8) ?? TryDecode(bytes, ShiftJis) ?? throw Unknown();
    }

    // 英字やカンマは、片方のバイトが 0 になる。どちら側に多いかで、並び順がわかる
    private static Encoding Utf16Of(byte[] bytes)
    {
        var second = bytes.Where((value, index) => value == 0 && index % 2 == 1).Count();
        var first = bytes.Count(value => value == 0) - second;

        return second >= first ? Utf16 : Utf16BigEndian;
    }

    private static string? TryDecode(byte[] bytes, Encoding encoding)
    {
        try
        {
            return encoding.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            // この文字コードではなかった。呼んだ側が、次の候補を試すか、利用者に知らせる
            return null;
        }
    }

    private static FormatException Unknown() =>
        new("文字コードがわかりません。UTF-8、UTF-16、Shift_JIS のどれかで保存してください");

    // 合わない文字を「�」に置き換えず、失敗にする
    private static Encoding Strict(int codePage) =>
        CodePagesEncodingProvider.Instance.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
        ?? Encoding.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
}
