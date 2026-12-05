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
    string Answer);

public sealed record QuizQuestionRow(
    QuizQuestionItem Left,
    QuizQuestionItem? Right);

public sealed record QuizSheetSection(
    QuizSectionKind Kind,
    string HeaderText,
    IReadOnlyList<QuizQuestionRow> Rows);

public sealed record QuizSheetPage(
    int PageNumber,
    int TotalPages,
    IReadOnlyList<QuizSheetSection> Sections);

public sealed record QuizDocumentModel(
    string Title,
    int TotalQuestions,
    bool ShowPageNumbers,
    IReadOnlyList<QuizSheetPage> Pages);

public static class FileExporter
{
    public const string DefaultTitle = "英単語テスト";
    public const int MaxQuestionsPerPage = 20;
    public const string AnswerRedHex = "CC0000";
    public const string BorderGrayHex = "666666";
    public const string PageNumberGrayHex = "555555";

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

    public static string FormatHeaderMetaLine(int totalQuestions) =>
        $"名前：＿＿＿＿＿＿＿＿＿＿＿＿　　点数：＿＿＿＿ / {totalQuestions}";

    // PDF・Word・プレビュー共通の小テスト構成を作成
    // （1ページ最大20問、セクション見出し全幅＋左→右の横並び2カラム、複数枚時のみページ番号あり）
    public static QuizDocumentModel BuildQuizDocument(
        List<QQ> etoJ,
        List<QQ> jtoE,
        string? title = null)
    {
        string resolvedTitle = ResolveTitle(title);

        var flatItems = new List<QuizQuestionItem>(etoJ.Count + jtoE.Count);

        for (int i = 0; i < etoJ.Count; i++)
            flatItems.Add(new QuizQuestionItem(QuizSectionKind.EtoJ, i + 1, etoJ[i].Qt, etoJ[i].As));

        for (int i = 0; i < jtoE.Count; i++)
            flatItems.Add(new QuizQuestionItem(QuizSectionKind.JtoE, i + 1, jtoE[i].Qt, jtoE[i].As));

        int totalPages = Math.Max(1, (flatItems.Count + MaxQuestionsPerPage - 1) / MaxQuestionsPerPage);
        bool showPageNumbers = totalPages > 1;
        var pages = new List<QuizSheetPage>(totalPages);
        var startedSections = new HashSet<QuizSectionKind>();

        for (int pageIndex = 0; pageIndex < totalPages; pageIndex++)
        {
            int start = pageIndex * MaxQuestionsPerPage;
            int count = Math.Min(MaxQuestionsPerPage, Math.Max(0, flatItems.Count - start));

            var sections = new List<QuizSheetSection>();
            int cursor = start;
            int end = start + count;

            while (cursor < end)
            {
                QuizSectionKind sectionKind = flatItems[cursor].Section;
                var sectionItems = new List<QuizQuestionItem>();

                while (cursor < end && flatItems[cursor].Section == sectionKind)
                {
                    sectionItems.Add(flatItems[cursor]);
                    cursor++;
                }

                bool isContinuation = startedSections.Contains(sectionKind);
                startedSections.Add(sectionKind);
                string headerText = GetSectionHeaderText(sectionKind, isContinuation);

                // 横書き順（左→右）で2問ずつ1行にまとめる
                var rows = new List<QuizQuestionRow>((sectionItems.Count + 1) / 2);
                for (int i = 0; i < sectionItems.Count; i += 2)
                {
                    QuizQuestionItem left = sectionItems[i];
                    QuizQuestionItem? right = i + 1 < sectionItems.Count ? sectionItems[i + 1] : null;
                    rows.Add(new QuizQuestionRow(left, right));
                }

                sections.Add(new QuizSheetSection(sectionKind, headerText, rows));
            }

            pages.Add(new QuizSheetPage(
                pageIndex + 1,
                totalPages,
                sections));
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
            (QuizSectionKind.EtoJ, true) => "【和訳(続)】",
            (QuizSectionKind.JtoE, false) => "【英訳】",
            (QuizSectionKind.JtoE, true) => "【英訳(続)】",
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
            page.Margin(36);
            page.DefaultTextStyle(x => x.FontSize(10.5f).FontFamily(PdfFontFamily));

            // Word出力と完全統一のレイアウト（タイトル → 名前/点数欄 → セクション見出し＋左右揃い横並び2カラム → 複数枚時のみページ番号）
            page.Content().Column(col =>
            {
                // タイトル
                col.Item()
                    .PaddingBottom(4)
                    .Text(pageTitle)
                    .FontSize(17)
                    .Bold();

                // 名前・点数記入欄（右寄せ・下線区切り）
                col.Item()
                    .PaddingBottom(10)
                    .BorderBottom(0.75f)
                    .BorderColor($"#{BorderGrayHex}")
                    .PaddingBottom(2)
                    .AlignRight()
                    .Text(FormatHeaderMetaLine(model.TotalQuestions))
                    .FontSize(10.5f);

                // セクションごとに全幅見出し＋左右同じ高さの2カラムテーブル
                for (int s = 0; s < sheet.Sections.Count; s++)
                {
                    var section = sheet.Sections[s];

                    col.Item()
                        .PaddingTop(s > 0 ? 10 : 2)
                        .PaddingBottom(6)
                        .Text(section.HeaderText)
                        .FontSize(11)
                        .Bold();

                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(48);
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(48);
                        });

                        uint rowIndex = 1;
                        foreach (var rowData in section.Rows)
                        {
                            // 問題文行（左右同じ開始高さ）
                            table.Cell().Row(rowIndex).Column(1)
                                .PaddingTop(2)
                                .PaddingBottom(4)
                                .Text($"{rowData.Left.NumberInSection}. {rowData.Left.Question}")
                                .FontSize(10.5f);

                            if (rowData.Right != null)
                            {
                                table.Cell().Row(rowIndex).Column(3)
                                    .PaddingTop(2)
                                    .PaddingBottom(4)
                                    .Text($"{rowData.Right.NumberInSection}. {rowData.Right.Question}")
                                    .FontSize(10.5f);
                            }

                            rowIndex++;

                            // 解答欄行（片方が複数行になっても下線の高さが左右完全一致）
                            ComposePdfAnswerCell(table.Cell().Row(rowIndex).Column(1), rowData.Left, isAnswerSheet);

                            if (rowData.Right != null)
                                ComposePdfAnswerCell(table.Cell().Row(rowIndex).Column(3), rowData.Right, isAnswerSheet);

                            rowIndex++;
                        }
                    });
                }

                // 複数枚のときのみページ番号を出力
                if (model.ShowPageNumbers)
                {
                    col.Item()
                        .PaddingTop(6)
                        .AlignCenter()
                        .Text($"{sheet.PageNumber} / {sheet.TotalPages}")
                        .FontSize(10)
                        .FontColor($"#{PageNumberGrayHex}");
                }
            });
        });
    }

    private static void ComposePdfAnswerCell(
        IContainer container,
        QuizQuestionItem item,
        bool isAnswerSheet)
    {
        var answerText = container
            .PaddingLeft(9)
            .PaddingTop(4)
            .PaddingBottom(14)
            .BorderBottom(0.75f)
            .BorderColor($"#{BorderGrayHex}")
            .PaddingBottom(3)
            .Text(isAnswerSheet ? item.Answer : "　")
            .FontSize(10.5f);

        if (isAnswerSheet)
            answerText.FontColor($"#{AnswerRedHex}");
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

    // Word出力（小テスト形式：セクション見出し全幅＋左右高さ揃え横並び2カラム・解答欄・赤字模範解答・20問ごと改ページ）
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
            FormatHeaderMetaLine(model.TotalQuestions),
            bold: false,
            fontSizeHalfPoints: 21,
            justification: JustificationValues.Right,
            bottomBorderColor: BorderGrayHex,
            spacingAfterTwips: 200));

        // セクションごとに全幅見出し＋行単位の2カラムテーブル（左右の高さが常に一致）
        for (int s = 0; s < sheet.Sections.Count; s++)
        {
            var section = sheet.Sections[s];

            body.AppendChild(CreateWordParagraph(
                section.HeaderText,
                bold: true,
                fontSizeHalfPoints: 22,
                spacingBeforeTwips: s > 0 ? 200 : 40,
                spacingAfterTwips: 120));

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

            foreach (var rowData in section.Rows)
            {
                var tableRow = new TableRow();
                tableRow.AppendChild(CreateWordQuestionCell(rowData.Left, isAnswerSheet, widthPct: "2400"));
                tableRow.AppendChild(CreateWordSpacerCell(widthPct: "200"));
                tableRow.AppendChild(CreateWordQuestionCell(rowData.Right, isAnswerSheet, widthPct: "2400"));
                table.AppendChild(tableRow);
            }

            body.AppendChild(table);
        }

        // 複数枚のときのみページ番号を出力
        if (model.ShowPageNumbers)
        {
            body.AppendChild(CreateWordParagraph(
                $"{sheet.PageNumber} / {sheet.TotalPages}",
                bold: false,
                fontSizeHalfPoints: 20,
                justification: JustificationValues.Center,
                colorHex: PageNumberGrayHex,
                spacingBeforeTwips: 120,
                spacingAfterTwips: 0));
        }
    }

    private static TableCell CreateWordQuestionCell(
        QuizQuestionItem? item,
        bool isAnswerSheet,
        string widthPct)
    {
        var cell = new TableCell(
            new TableCellProperties(
                new TableCellWidth { Width = widthPct, Type = TableWidthUnitValues.Pct },
                new TableCellVerticalAlignment { Val = TableVerticalAlignmentValues.Top }));

        if (item == null)
        {
            cell.AppendChild(new Paragraph());
            return cell;
        }

        // 問題文
        cell.AppendChild(CreateWordParagraph(
            $"{item.NumberInSection}. {item.Question}",
            bold: false,
            fontSizeHalfPoints: 21,
            spacingBeforeTwips: 40,
            spacingAfterTwips: 80));

        // すぐ下の解答欄（解答用紙は赤字で模範解答を記入）
        cell.AppendChild(CreateWordParagraph(
            isAnswerSheet ? item.Answer : "　",
            bold: false,
            fontSizeHalfPoints: 21,
            colorHex: isAnswerSheet ? AnswerRedHex : null,
            bottomBorderColor: BorderGrayHex,
            leftIndentTwips: 180,
            spacingBeforeTwips: 80,
            spacingAfterTwips: 280));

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
