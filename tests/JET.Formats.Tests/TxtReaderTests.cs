using System.Text;
using JET.Formats.PlainText;
using JET.Sources;

namespace JET.Formats.Tests;

// 先生が用意した txt のファイルを読む。
//
// ■ 書き方: カンマで区切り、字下げした行は、すぐ上の浅い行の中に入る
//
// ■ 文字コードの見分け方: 間違えにくいものから順に調べ、最初に合ったもので読む
//
//     先頭に目印（BOM）がある     ─→ 目印のとおり
//     値が 0 のバイトがある       ─→ UTF-16（英字やカンマの片方のバイトが 0 になる）
//     UTF-8 の決まりに合う        ─→ UTF-8
//     Shift_JIS の決まりに合う    ─→ Shift_JIS
//     どれにも合わない            ─→ 誤り
[TestClass]
public sealed class TxtReaderTests
{
    private static readonly Encoding ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932)!;

    [TestMethod]
    public void 英語と日本語をカンマで区切った行を_前後の空白を除いて読む()
    {
        Assert.AreEqual("[apple][りんご]\n[book][本]\n", Read("apple,りんご\nbook , 本  \n"));
    }

    [TestMethod]
    public void 単語として使えない行も_捨てずに書いてあったとおり渡す()
    {
        Assert.AreEqual(
            "[no_comma_line]\n[a][b][c]\n[apple][]\n[][りんご]\n[school][学校]\n",
            Read("\n   \nno_comma_line\na,b,c\napple,\n,りんご\nschool,学校"));
    }

    [TestMethod]
    public void 字下げしたメモは_入れ子のまま読む()
    {
        Assert.AreEqual(
            "[Lesson 1]\n    [apple][りんご]\n    [run]\n        [走る]\n        [経営する]\n",
            Read("Lesson 1\n  apple,りんご\n  run\n    走る\n    経営する\n"));
    }

    [TestMethod]
    public void 何も書いていないファイルは_行がない()
    {
        Assert.AreEqual("", Read(""));
    }

    [TestMethod]
    [DataRow("\r\n", DisplayName = "Windows")]
    [DataRow("\n", DisplayName = "macOS、Linux")]
    [DataRow("\r", DisplayName = "昔の Mac")]
    public void どの環境の改行でも_行に分ける(string newLine)
    {
        Assert.AreEqual("[apple][りんご]\n[dog][犬]\n", Read($"apple,りんご{newLine}dog,犬"));
    }

    [TestMethod]
    [DataRow("apple,りんご\r\nprice,①髙い～", "[apple][りんご]\n[price][①髙い～]\n", DisplayName = "ふつうの単語と、機種に依存する文字")]
    [DataRow("dog,いぬ", "[dog][いぬ]\n", DisplayName = "UTF-16 が、偶然 UTF-8 としても読めてしまう単語")]
    [DataRow("dog,犬", "[dog][犬]\n", DisplayName = "UTF-8 が、偶然 Shift_JIS としても読めてしまう単語")]
    [DataRow("\u3000apple,一つ", "[apple][一つ]\n", DisplayName = "全角の空白で始まり、UTF-16 で最初の 0 が逆の側に来る")]
    [DataRow("apple,apple", "[apple][apple]\n", DisplayName = "英字だけ")]
    public void どの文字コードで保存しても_同じように読む(string text, string expected)
    {
        foreach (var encoding in new[] { new UTF8Encoding(), ShiftJis, Encoding.Unicode, Encoding.BigEndianUnicode })
        {
            Assert.AreEqual(expected, Read(encoding.GetBytes(text)), $"{encoding.WebName} 目印なし");
            Assert.AreEqual(expected, Read([.. encoding.GetPreamble(), .. encoding.GetBytes(text)]), $"{encoding.WebName} 目印つき");
        }

        Assert.AreEqual(expected, Read([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)]), "utf-8 目印つき");
    }

    [TestMethod]
    [DataRow(new byte[] { 0x61, 0x2C, 0x81 }, DisplayName = "文字の途中で終わっている")]
    [DataRow(new byte[] { 0xEF, 0xBB, 0xBF, 0x82, 0xA0 }, DisplayName = "UTF-8 の目印なのに、中身が違う")]
    [DataRow(new byte[] { 0xFF, 0xFE, 0x61 }, DisplayName = "UTF-16 の目印なのに、半端に終わっている")]
    public void 文字コードがわからなければ_文字化けさせずに知らせる(byte[] file)
    {
        var error = Assert.ThrowsExactly<FormatException>(() => Read(file));

        StringAssert.Contains(error.Message, "文字コード");
    }

    [TestMethod]
    public void 読み終えても_渡されたファイルは閉じない()
    {
        using var file = new MemoryStream(Encoding.UTF8.GetBytes("apple,りんご"));

        new TxtReader().Read(file);

        Assert.IsTrue(file.CanRead);
    }

    private static string Read(string text) => Read(Encoding.UTF8.GetBytes(text));

    private static string Read(byte[] file)
    {
        using var stream = new MemoryStream(file);

        return Draw(new TxtReader().Read(stream).Lines, depth: 0);
    }

    // 文字は [ ] で囲み、行の中の行は半角 4 文字分ずつ下げる
    private static string Draw(IEnumerable<Line> lines, int depth) => string.Concat(lines.Select(line =>
        $"{new string(' ', depth * 4)}{string.Concat(line.Texts.Select(text => $"[{text}]"))}\n{Draw(line.Inside, depth + 1)}"));
}
