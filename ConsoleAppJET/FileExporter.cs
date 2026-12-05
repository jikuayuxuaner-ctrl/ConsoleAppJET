using System;
using System.Collections.Generic;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

public class QQ
{
    public string Qt { get; set; }
    public string As { get; set; }

    public QQ(string que, string ans)
    {
        Qt = que;
        As = ans;
    }
}

public static class FileExporter
{
    // PDFに使うフォント（Assets/Fonts に同梱、実行ファイルへ埋め込み）
    private const string PdfFontFamily = "Noto Sans JP";

    private static readonly object FontLock = new();
    private static bool fontsRegistered;

    private static void RegisterFonts()
    {
        lock (FontLock)
        {
            if (fontsRegistered)
                return;

            var assembly = typeof(FileExporter).Assembly;
            foreach (string name in new[] { "Fonts.NotoSansJP-Regular.otf", "Fonts.NotoSansJP-Bold.otf" })
                QuestPDF.Drawing.FontManager.RegisterFontFromEmbeddedResource(assembly, name);

            fontsRegistered = true;
        }
    }

    // PDF出力
    public static void ExportPdf(
        List<QQ> ques,
        List<QQ> japaneseToEnglish,
        string filePath)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFonts();

        QuestPDF.Fluent.Document.Create(container =>
        {
            // 問題ページ
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(12).FontFamily(PdfFontFamily));

                page.Header()
                    .Text("英単語テスト")
                    .FontSize(22)
                    .Bold();

                page.Content().Column(column =>
                {
                    column.Spacing(10);

                    // 和訳問題
                    column.Item()
                        .Text("【和訳】")
                        .FontSize(16)
                        .Bold();

                    for (int i = 0; i < ques.Count; i++)
                    {
                        column.Item().Text(
                            $"{i + 1}. {ques[i].Qt}"
                        );
                    }

                    // 英訳問題
                    column.Item()
                        .PaddingTop(20)
                        .Text("【英訳】")
                        .FontSize(16)
                        .Bold();

                    for (int i = 0; i < japaneseToEnglish.Count; i++)
                    {
                        column.Item().Text(
                            $"{i + 1}. {japaneseToEnglish[i].Qt}"
                        );
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });

            // 解答ページ（改ページ）
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(12).FontFamily(PdfFontFamily));

                page.Header()
                    .Text("英単語テスト 解答")
                    .FontSize(22)
                    .Bold();

                page.Content().Column(column =>
                {
                    column.Spacing(10);

                    // 和訳の解答
                    column.Item()
                        .Text("【和訳解答】")
                        .FontSize(16)
                        .Bold();

                    for (int i = 0; i < ques.Count; i++)
                    {
                        column.Item().Text(
                            $"{i + 1}. {ques[i].As}"
                        );
                    }

                    // 英訳の解答
                    column.Item()
                        .PaddingTop(20)
                        .Text("【英訳解答】")
                        .FontSize(16)
                        .Bold();

                    for (int i = 0; i < japaneseToEnglish.Count; i++)
                    {
                        column.Item().Text(
                            $"{i + 1}. {japaneseToEnglish[i].As}"
                        );
                    }
                });

                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });

        }).GeneratePdf(filePath);
    }

    // Word出力
    public static void ExportWord(
        List<QQ> questions,
        List<QQ> japaneseToEnglish,
        string filePath)
    {
        using (WordprocessingDocument document =
            WordprocessingDocument.Create(
                filePath,
                WordprocessingDocumentType.Document))
        {
            MainDocumentPart mainPart =
                document.AddMainDocumentPart();

            mainPart.Document =
                new DocumentFormat.OpenXml.Wordprocessing.Document();

            Body body = mainPart.Document.AppendChild(new Body());

            // タイトル
            AddParagraph(body, "英単語テスト", true, 32);

            // 第1部：和訳問題
            AddParagraph(body, "【和訳】", true, 24);

            for (int i = 0; i < questions.Count; i++)
            {
                AddParagraph(
                    body,
                    $"{i + 1}. {questions[i].Qt}",
                    false,
                    22
                );
            }

            // 第2部：英訳問題
            AddParagraph(body, "【英訳】", true, 24);

            for (int i = 0; i < japaneseToEnglish.Count; i++)
            {
                AddParagraph(
                    body,
                    $"{i + 1}. {japaneseToEnglish[i].Qt}",
                    false,
                    22
                );
            }

            // 改ページ
            Paragraph pageBreakParagraph = new Paragraph(
                new Run(
                    new Break()
                    {
                        Type = BreakValues.Page
                    }
                )
            );

            body.AppendChild(pageBreakParagraph);

            // 解答
            AddParagraph(body, "【和訳解答】", true, 24);

            for (int i = 0; i < questions.Count; i++)
            {
                AddParagraph(
                    body,
                    $"{i + 1}. {questions[i].As}",
                    false,
                    22
                );
            }

            AddParagraph(body, "【英訳解答】", true, 24);

            for (int i = 0; i < japaneseToEnglish.Count; i++)
            {
                AddParagraph(
                    body,
                    $"{i + 1}. {japaneseToEnglish[i].As}",
                    false,
                    22
                );
            }

            mainPart.Document.Save();
        }
    }

    // Word用の段落作成
    private static void AddParagraph(
        Body body,
        string text,
        bool bold,
        int fontSize)
    {
        RunProperties properties = new RunProperties(
            new RunFonts()
            {
                Ascii = "Yu Gothic",
                HighAnsi = "Yu Gothic",
                EastAsia = "Yu Gothic"
            },
            new FontSize()
            {
                Val = fontSize.ToString()
            }
        );

        if (bold)
        {
            properties.Append(new Bold());
        }

        Run run = new Run(
            properties,
            new DocumentFormat.OpenXml.Wordprocessing.Text(text)
            {
                Space = SpaceProcessingModeValues.Preserve
            }
        );

        Paragraph paragraph = new Paragraph(run);

        body.AppendChild(paragraph);
    }
}