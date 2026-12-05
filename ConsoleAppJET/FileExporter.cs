using System;
using System.Collections.Generic;
using System.Linq;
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

public enum QuizSectionKind
{
    EtoJ,
    JtoE,
}

public sealed record QuizQuestionItem(
    QuizSectionKind Section,
    int NumberInSection,
    string Question,
    string Answer,
    bool ShowSectionHeader,
    string? SectionHeaderText);

public sealed record QuizSheetPage(
    int PageNumber,
    int TotalPages,
    IReadOnlyList<QuizQuestionItem> LeftColumn,
    IReadOnlyList<QuizQuestionItem> RightColumn);

public sealed record QuizDocumentModel(
    string Title,
    int TotalQuestions,
    bool ShowPageNumbers,
    IReadOnlyList<QuizSheetPage> Pages);

public static class FileExporter
{
    public const string DefaultTitle = "英単語テスト";
    public const int MaxQuestionsPerPage = 20;
    public const int QuestionsPerColumn = 10;
    public const string AnswerRedHex = "CC0000";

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

    public static string ResolveTitle(string? title) =>
        string.IsNullOrWhiteSpace(title) ? DefaultTitle : title.Trim();

    // PDF・Word・プレビュー共通の小テスト構成を作成（1ページ最大20問、複数枚時のみページ番号あり）
    public static QuizDocumentModel BuildQuizDocument(
        List<QQ> etoJ,
        List<QQ> jtoE,
        string? title = null)
    {
        string resolvedTitle = ResolveTitle(title);

        var flatItems = new List<(QuizSectionKind Section, int Number, string Question, string Answer)>(
            etoJ.Count + jtoE.Count);

        for (int i = 0; i < etoJ.Count; i++)
            flatItems.Add((QuizSectionKind.EtoJ, i + 1, etoJ[i].Qt, etoJ[i].As));

        for (int i = 0; i < jtoE.Count; i++)
            flatItems.Add((QuizSectionKind.JtoE, i + 1, jtoE[i].Qt, jtoE[i].As));

        int totalPages = Math.Max(1, (flatItems.Count + MaxQuestionsPerPage - 1) / MaxQuestionsPerPage);
        bool showPageNumbers = totalPages > 1;
        var pages = new List<QuizSheetPage>(totalPages);

        var startedSections = new HashSet<QuizSectionKind>();

        for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
        {
            int start = pageIndex * MaxQuestionsPerPage;
            int count = Math.Min(MaxQuestionsPerPage, Math.Max(0, flatItems.Count - start));

            var pageItems = new List<QuizQuestionItem>(count);
            QuizSectionKind? lastSectionOnPage = null;

            for (int i = 0; i < count; i++)
            {
                var raw = flatItems[start + i];
                bool showHeader = lastSectionOnPage != raw.Section;
                string? headerText = null;

                if (showHeader)
                {
                    bool isContinuation = startedSections.Contains(raw.Section);
                    headerText = GetSectionHeaderText(raw.Section, isContinuation);
                }

                startedSections.Add(raw.Section);
                lastSectionOnPage = raw.Section;

                pageItems.Add(new QuizQuestionItem(
                    raw.Section,
                    raw.Number,
                    raw.Question,
                    raw.Answer,
                    showHeader,
                    headerText));
            }

            var leftColumn = pageItems.Take(QuestionsPerColumn).ToList();
            var rightColumn = pageItems.Skip(QuestionsPerColumn).ToList();

            pages.Add(new QuizSheetPage(
                pageIndex + 1,
                totalPages,
                leftColumn,
                rightColumn));
        }

        return new QuizDocumentModel(
            resolvedTitle,
            flatItems.Count,
            showPageNumbers,
            pages);
    }

    private static string GetSectionHeaderText(QuizSectionKind section, bool isContinuation) =>
        (section, isContinuation) switch
        {
            (QuizSectionKind.EtoJ, false) => "【和訳】",
            (QuizSectionKind.EtoJ, true) => "【和訳（つづき）】",
            (QuizSectionKind.JtoE, false) => "【英訳】",
            (QuizSectionKind.JtoE, true) => "【英訳（つづき）】",
            _ => string.Empty,
        };

    // PDFドキュメント生成（出力・プレビュー共通）
    private static IDocument CreatePdfDocument(QuizDocumentModel model)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        RegisterFonts();

        return QuestPDF.Fluent.Document.Create(container =>
        {
            // 問題用紙ページ群
            foreach (var sheet in model.Pages)
                ComposePdfSheetPage(container, model, sheet, isAnswerSheet: false);

            // 解答用紙ページ群（問題用紙と同じ形式で、解答欄に赤字で模範解答を記入）
            foreach (var sheet in model.Pages)
                ComposePdfSheetPage(container, model, sheet, isAnswerSheet: true);
        });
    }

    private static void ComposePdfSheetPage(
        IDocumentContainer container,
        QuizDocumentModel model,
        QuizSheetPage sheet,
        bool isAnswerSheet)
    {
        string pageTitle = isAnswerSheet ? $"{model.Title}（解答）" : model.Title;

        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(x => x.FontSize(10.5f).FontFamily(PdfFontFamily));

            // 最上部：タイトル・名前・点数欄
            page.Header()
                .PaddingBottom(10)
                .BorderBottom(1)
                .BorderColor(Colors.Grey.Darken1)
                .Column(header =>
                {
                    header.Spacing(6);

                    header.Item()
                        .Text(pageTitle)
                        .FontSize(18)
                        .Bold();

                    header.Item().Row(row =>
                    {
                        row.RelativeItem();

                        row.ConstantItem(36)
                            .AlignBottom()
                            .Text("名前")
                            .FontSize(10.5f);

                        row.ConstantItem(175)
                            .MinHeight(18)
                            .BorderBottom(0.8f)
                            .BorderColor(Colors.Grey.Darken2);

                        row.ConstantItem(18);

                        row.ConstantItem(36)
                            .AlignBottom()
                            .Text("点数")
                            .FontSize(10.5f);

                        row.ConstantItem(55)
                            .MinHeight(18)
                            .BorderBottom(0.8f)
                            .BorderColor(Colors.Grey.Darken2);

                        row.AutoItem()
                            .PaddingLeft(4)
                            .AlignBottom()
                            .Text($"/ {model.TotalQuestions}")
                            .FontSize(10.5f);
                    });
                });

            // 本文：2カラム（左10問・右10問、各問題のすぐ下に解答欄）
            page.Content()
                .PaddingTop(10)
                .Row(row =>
                {
                    row.RelativeItem().Column(col =>
                        ComposePdfQuestionColumn(col, sheet.LeftColumn, isAnswerSheet));

                    row.ConstantItem(20);

                    row.RelativeItem().Column(col =>
                        ComposePdfQuestionColumn(col, sheet.RightColumn, isAnswerSheet));
                });

            // 複数枚のときのみページ番号を表示
            if (model.ShowPageNumbers)
            {
                page.Footer()
                    .PaddingTop(6)
                    .AlignCenter()
                    .Text($"{sheet.PageNumber} / {sheet.TotalPages}")
                    .FontSize(10)
                    .FontColor(Colors.Grey.Darken1);
            }
        });
    }

    private static void ComposePdfQuestionColumn(
        ColumnDescriptor column,
        IReadOnlyList<QuizQuestionItem> items,
        bool isAnswerSheet)
    {
        column.Spacing(6);

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];

            if (item.ShowSectionHeader && !string.IsNullOrEmpty(item.SectionHeaderText))
            {
                column.Item()
                    .PaddingTop(i > 0 ? 4 : 0)
                    .Text(item.SectionHeaderText)
                    .FontSize(11)
                    .Bold();
            }

            column.Item().Column(qCol =>
            {
                qCol.Spacing(2);

                qCol.Item()
                    .Text($"{item.NumberInSection}. {item.Question}")
                    .FontSize(10.5f);

                var answerBox = qCol.Item()
                    .PaddingLeft(12)
                    .MinHeight(20)
                    .BorderBottom(0.8f)
                    .BorderColor(Colors.Grey.Darken1)
                    .PaddingBottom(2)
                    .AlignBottom();

                if (isAnswerSheet)
                {
                    answerBox
                        .Text(item.Answer)
                        .FontSize(10.5f)
                        .FontColor($"#{AnswerRedHex}");
                }
            });
        }
    }

    // PDF出力
    public static void ExportPdf(
        List<QQ> ques,
        List<QQ> japaneseToEnglish,
        string filePath,
        string? title = null)
    {
        var model = BuildQuizDocument(ques, japaneseToEnglish, title);
        CreatePdfDocument(model).GeneratePdf(filePath);
    }

    // PDFプレビュー用のページ画像（PNG）を生成
    public static IReadOnlyList<byte[]> RenderPdfPreviewImages(
        List<QQ> ques,
        List<QQ> japaneseToEnglish,
        string? title = null,
        int rasterDpi = 144)
    {
        var settings = new ImageGenerationSettings
        {
            ImageFormat = ImageFormat.Png,
            RasterDpi = rasterDpi,
        };

        var model = BuildQuizDocument(ques, japaneseToEnglish, title);
        return CreatePdfDocument(model)
            .GenerateImages(settings)
            .ToList();
    }

    // Word出力（小テスト形式：2カラム・解答欄・赤字模範解答・20問ごと改ページ）
    public static void ExportWord(
        List<QQ> questions,
        List<QQ> japaneseToEnglish,
        string filePath,
        string? title = null)
    {
        QuizDocumentModel model = BuildQuizDocument(questions, japaneseToEnglish, title);

        using WordprocessingDocument document =
            WordprocessingDocument.Create(
                filePath,
                WordprocessingDocumentType.Document);

        MainDocumentPart mainPart = document.AddMainDocumentPart();
        mainPart.Document = new DocumentFormat.OpenXml.Wordprocessing.Document();
        Body body = mainPart.Document.AppendChild(new Body());

        // 問題用紙 + 解答用紙を順番に出力
        var sheetEntries = new List<(QuizSheetPage Sheet, bool IsAnswerSheet)>(model.Pages.Count * 2);
        foreach (var sheet in model.Pages)
            sheetEntries.Add((sheet, false));
        foreach (var sheet in model.Pages)
            sheetEntries.Add((sheet, true));

        for (int index = 0; index < sheetEntries.Count; index++)
        {
            var (sheet, isAnswerSheet) = sheetEntries[index];
            AppendWordSheetPage(body, model, sheet, isAnswerSheet);

            if (index < sheetEntries.Count - 1)
                AppendWordPageBreak(body);
        }

        // A4サイズ・余白設定
        body.AppendChild(new SectionProperties(
            new DocumentFormat.OpenXml.Wordprocessing.PageSize { Width = 11906U, Height = 16838U },
            new PageMargin
            {
                Top = 720,
                Bottom = 720,
                Left = 720U,
                Right = 720U,
                Header = 360U,
                Footer = 360U,
                Gutter = 0U,
            }));

        mainPart.Document.Save();
    }

    private static void AppendWordSheetPage(
        Body body,
        QuizDocumentModel model,
        QuizSheetPage sheet,
        bool isAnswerSheet)
    {
        string pageTitle = isAnswerSheet ? $"{model.Title}（解答）" : model.Title;

        // タイトル
        body.AppendChild(CreateWordParagraph(
            pageTitle,
            bold: true,
            fontSizeHalfPoints: 34,
            spacingAfterTwips: 80));

        // 名前・点数記入欄（下線区切り）
        body.AppendChild(CreateWordParagraph(
            $"名前：＿＿＿＿＿＿＿＿＿＿＿＿　　点数：＿＿＿＿ / {model.TotalQuestions}",
            bold: false,
            fontSizeHalfPoints: 21,
            justification: JustificationValues.Right,
            bottomBorderColor: "666666",
            spacingAfterTwips: 160));

        // 2カラム問題・解答欄テーブル
        var table = new Table();
        table.AppendChild(new TableProperties(
            new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
            new TableBorders(
                new TopBorder { Val = BorderValues.None },
                new BottomBorder { Val = BorderValues.None },
                new LeftBorder { Val = BorderValues.None },
                new RightBorder { Val = BorderValues.None },
                new InsideHorizontalBorder { Val = BorderValues.None },
                new InsideVerticalBorder { Val = BorderValues.None })));

        var row = new TableRow();
        row.AppendChild(CreateWordQuestionCell(sheet.LeftColumn, isAnswerSheet, widthPct: "2400"));
        row.AppendChild(CreateWordSpacerCell(widthPct: "200"));
        row.AppendChild(CreateWordQuestionCell(sheet.RightColumn, isAnswerSheet, widthPct: "2400"));
        table.AppendChild(row);
        body.AppendChild(table);

        // 複数枚のときのみページ番号を出力
        if (model.ShowPageNumbers)
        {
            body.AppendChild(CreateWordParagraph(
                $"{sheet.PageNumber} / {sheet.TotalPages}",
                bold: false,
                fontSizeHalfPoints: 20,
                justification: JustificationValues.Center,
                colorHex: "555555",
                spacingBeforeTwips: 120,
                spacingAfterTwips: 0));
        }
    }

    private static TableCell CreateWordQuestionCell(
        IReadOnlyList<QuizQuestionItem> items,
        bool isAnswerSheet,
        string widthPct)
    {
        var cell = new TableCell(
            new TableCellProperties(
                new TableCellWidth { Width = widthPct, Type = TableWidthUnitValues.Pct },
                new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Top }));

        if (items.Count == 0)
        {
            cell.AppendChild(new Paragraph());
            return cell;
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];

            if (item.ShowSectionHeader && !string.IsNullOrEmpty(item.SectionHeaderText))
            {
                cell.AppendChild(CreateWordParagraph(
                    item.SectionHeaderText,
                    bold: true,
                    fontSizeHalfPoints: 22,
                    spacingBeforeTwips: i > 0 ? 100 : 0,
                    spacingAfterTwips: 60));
            }

            // 問題文
            cell.AppendChild(CreateWordParagraph(
                $"{item.NumberInSection}. {item.Question}",
                bold: false,
                fontSizeHalfPoints: 21,
                spacingBeforeTwips: 20,
                spacingAfterTwips: 40));

            // すぐ下の解答欄（解答用紙は赤字で模範解答を記入）
            cell.AppendChild(CreateWordParagraph(
                isAnswerSheet ? item.Answer : "　",
                bold: false,
                fontSizeHalfPoints: 21,
                colorHex: isAnswerSheet ? AnswerRedHex : null,
                bottomBorderColor: "666666",
                leftIndentTwips: 180,
                spacingBeforeTwips: 20,
                spacingAfterTwips: 100));
        }

        return cell;
    }

    private static TableCell CreateWordSpacerCell(string widthPct) =>
        new(
            new TableCellProperties(
                new TableCellWidth { Width = widthPct, Type = TableWidthUnitValues.Pct }),
            new Paragraph());

    private static void AppendWordPageBreak(Body body)
    {
        body.AppendChild(new Paragraph(
            new Run(new Break { Type = BreakValues.Page })));
    }

    private static Paragraph CreateWordParagraph(
        string text,
        bool bold,
        int fontSizeHalfPoints,
        JustificationValues? justification = null,
        string? colorHex = null,
        string? bottomBorderColor = null,
        int leftIndentTwips = 0,
        int spacingBeforeTwips = 0,
        int spacingAfterTwips = 60)
    {
        var pProps = new ParagraphProperties();

        if (!string.IsNullOrEmpty(bottomBorderColor))
        {
            pProps.Append(new ParagraphBorders(
                new BottomBorder
                {
                    Val = BorderValues.Single,
                    Size = 6U,
                    Space = 2U,
                    Color = bottomBorderColor,
                }));
        }

        pProps.Append(new SpacingBetweenLines
        {
            Before = spacingBeforeTwips.ToString(),
            After = spacingAfterTwips.ToString(),
        });

        if (leftIndentTwips > 0)
            pProps.Append(new Indentation { Left = leftIndentTwips.ToString() });

        if (justification != null)
            pProps.Append(new Justification { Val = justification });

        var rProps = new RunProperties(
            new RunFonts
            {
                Ascii = "Yu Gothic",
                HighAnsi = "Yu Gothic",
                EastAsia = "Yu Gothic",
            });

        if (bold)
            rProps.Append(new Bold());

        if (!string.IsNullOrEmpty(colorHex))
            rProps.Append(new DocumentFormat.OpenXml.Wordprocessing.Color { Val = colorHex });

        rProps.Append(new FontSize { Val = fontSizeHalfPoints.ToString() });

        var run = new Run(
            rProps,
            new DocumentFormat.OpenXml.Wordprocessing.Text(text)
            {
                Space = SpaceProcessingModeValues.Preserve,
            });

        return new Paragraph(pProps, run);
    }
}
