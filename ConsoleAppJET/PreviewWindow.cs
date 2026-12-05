using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace ConsoleAppJET;

public enum ExportFormat
{
    Pdf,
    Word,
}

public class PreviewWindow : Window
{
    private readonly ExportFormat format;
    private readonly string quizTitle;
    private readonly Func<(List<QQ> EtoJ, List<QQ> JtoE)> regenerateQuestions;
    private readonly List<Bitmap> ownedBitmaps = new();
    private readonly List<string> tempPdfFiles = new();

    private readonly TextBlock summaryLabel;
    private readonly TextBlock pageInfoLabel;
    private readonly Button openExternalButton;
    private readonly Button regenerateButton;
    private readonly Button saveButton;
    private readonly StackPanel pagesPanel;
    private readonly ScrollViewer scrollViewer;

    private string? currentTempPdfPath;
    private int renderGeneration;

    public (List<QQ> EtoJ, List<QQ> JtoE) SelectedQuestions { get; private set; }

    public PreviewWindow(
        ExportFormat format,
        string quizTitle,
        (List<QQ> EtoJ, List<QQ> JtoE) initialQuestions,
        Func<(List<QQ> EtoJ, List<QQ> JtoE)> regenerateQuestions)
    {
        this.format = format;
        this.quizTitle = FileExporter.ResolveTitle(quizTitle);
        this.regenerateQuestions = regenerateQuestions;
        SelectedQuestions = initialQuestions;

        string formatName = format == ExportFormat.Pdf ? "PDF" : "Word";

        Title = $"{formatName}出力 プレビュー";
        Width = 640;
        Height = 500;
        MinWidth = 460;
        MinHeight = 360;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        summaryLabel = new TextBlock
        {
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };

        pageInfoLabel = new TextBlock
        {
            Foreground = new SolidColorBrush(Color.Parse("#4B5563")),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
        };

        openExternalButton = new Button
        {
            Content = "既定アプリで開く",
            Width = 140,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsVisible = format == ExportFormat.Pdf,
        };
        openExternalButton.Click += async (_, _) => await OpenCurrentPdfInSystemViewerAsync();

        regenerateButton = new Button
        {
            Content = "再抽選",
            Width = 90,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        regenerateButton.Click += async (_, _) =>
        {
            SelectedQuestions = this.regenerateQuestions();
            await RenderPreviewAsync();
        };

        var headerInfo = new StackPanel
        {
            Spacing = 2,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { summaryLabel, pageInfoLabel },
        };

        var headerActions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { openExternalButton, regenerateButton },
        };

        var headerGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            Margin = new Thickness(16, 10),
        };
        Grid.SetColumn(headerInfo, 0);
        Grid.SetColumn(headerActions, 1);
        headerGrid.Children.Add(headerInfo);
        headerGrid.Children.Add(headerActions);

        var headerBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#F9FAFB")),
            BorderBrush = new SolidColorBrush(Color.Parse("#E5E7EB")),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = headerGrid,
        };

        pagesPanel = new StackPanel
        {
            Spacing = 20,
            Margin = new Thickness(20),
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        scrollViewer = new ScrollViewer
        {
            Background = new SolidColorBrush(Color.Parse("#E5E7EB")),
            Content = pagesPanel,
        };

        var cancelButton = new Button
        {
            Content = "キャンセル",
            Width = 110,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsCancel = true,
        };
        cancelButton.Click += (_, _) => Close(false);

        saveButton = new Button
        {
            Content = $"{formatName}を保存",
            Width = 130,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            IsDefault = true,
        };
        saveButton.Classes.Add("accent");
        saveButton.Click += (_, _) => Close(true);

        var footerPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 12,
            Margin = new Thickness(16, 10),
            Children = { cancelButton, saveButton },
        };

        var footerBorder = new Border
        {
            Background = new SolidColorBrush(Color.Parse("#F9FAFB")),
            BorderBrush = new SolidColorBrush(Color.Parse("#E5E7EB")),
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = footerPanel,
        };

        var root = new DockPanel();
        DockPanel.SetDock(headerBorder, Dock.Top);
        DockPanel.SetDock(footerBorder, Dock.Bottom);
        root.Children.Add(headerBorder);
        root.Children.Add(footerBorder);
        root.Children.Add(scrollViewer);

        Content = root;

        Opened += async (_, _) => await RenderPreviewAsync();
        Closed += (_, _) => CleanupResources();
    }

    private async Task RenderPreviewAsync()
    {
        int currentGeneration = ++renderGeneration;
        var (etoj, jtoe) = SelectedQuestions;

        summaryLabel.Text = $"{quizTitle}（和訳 {etoj.Count}問 / 英訳 {jtoe.Count}問・計 {etoj.Count + jtoe.Count}問）";

        if (format == ExportFormat.Pdf)
        {
            await RenderPdfPreviewAsync(etoj, jtoe, currentGeneration);
        }
        else
        {
            RenderWordPreview(etoj, jtoe);
        }

        scrollViewer.Offset = Vector.Zero;
    }

    private async Task RenderPdfPreviewAsync(List<QQ> etoj, List<QQ> jtoe, int generation)
    {
        currentTempPdfPath = null;
        pageInfoLabel.Text = "PDFプレビューを生成中...";
        openExternalButton.IsEnabled = false;
        regenerateButton.IsEnabled = false;
        saveButton.IsEnabled = false;

        pagesPanel.Children.Clear();
        DisposeBitmaps();
        pagesPanel.Children.Add(new TextBlock
        {
            Text = "プレビューを生成しています...",
            Margin = new Thickness(0, 40, 0, 0),
            Foreground = new SolidColorBrush(Color.Parse("#374151")),
        });

        try
        {
            var imageBytesList = await Task.Run(() =>
                FileExporter.RenderPdfPreviewImages(etoj, jtoe, quizTitle));

            if (generation != renderGeneration)
                return;

            pagesPanel.Children.Clear();

            int sheetCount = imageBytesList.Count / 2;

            for (int i = 0; i < imageBytesList.Count; i++)
            {
                using var stream = new MemoryStream(imageBytesList[i]);
                var bitmap = new Bitmap(stream);
                ownedBitmaps.Add(bitmap);

                var pageCard = new Border
                {
                    Background = Brushes.White,
                    BorderBrush = new SolidColorBrush(Color.Parse("#CBD5E1")),
                    BorderThickness = new Thickness(1),
                    BoxShadow = new BoxShadows(new BoxShadow
                    {
                        OffsetX = 0,
                        OffsetY = 2,
                        Blur = 8,
                        Color = Color.FromArgb(40, 0, 0, 0),
                    }),
                    Child = new Image
                    {
                        Source = bitmap,
                        MaxWidth = 560,
                        Stretch = Stretch.Uniform,
                    },
                };

                string captionText = sheetCount > 0 && imageBytesList.Count == sheetCount * 2
                    ? (i < sheetCount
                        ? (sheetCount > 1 ? $"問題用紙 {i + 1} / {sheetCount}" : "問題用紙")
                        : (sheetCount > 1 ? $"解答用紙 {i - sheetCount + 1} / {sheetCount}" : "解答用紙"))
                    : $"ページ {i + 1} / {imageBytesList.Count}";

                var caption = new TextBlock
                {
                    Text = captionText,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#4B5563")),
                    FontSize = 12,
                };

                pagesPanel.Children.Add(new StackPanel
                {
                    Spacing = 6,
                    Children = { pageCard, caption },
                });
            }

            pageInfoLabel.Text = $"全 {imageBytesList.Count} ページ（問題 {sheetCount}枚・解答 {sheetCount}枚 / PDFプレビュー）";

            openExternalButton.IsEnabled = true;
            saveButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            if (generation != renderGeneration)
                return;

            pagesPanel.Children.Clear();
            pagesPanel.Children.Add(new TextBlock
            {
                Text = $"プレビューの生成に失敗しました。\n{ex.Message}",
                Foreground = Brushes.Crimson,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 520,
            });
            pageInfoLabel.Text = "プレビュー生成エラー";
        }
        finally
        {
            if (generation == renderGeneration)
                regenerateButton.IsEnabled = true;
        }
    }

    private async Task OpenCurrentPdfInSystemViewerAsync()
    {
        int generation = renderGeneration;
        openExternalButton.IsEnabled = false;

        try
        {
            if (string.IsNullOrEmpty(currentTempPdfPath) || !File.Exists(currentTempPdfPath))
            {
                var (etoj, jtoe) = SelectedQuestions;
                string tempPdfPath = Path.Combine(
                    Path.GetTempPath(),
                    $"JET_preview_{Guid.NewGuid():N}.pdf");

                await Task.Run(() => FileExporter.ExportPdf(etoj, jtoe, tempPdfPath, quizTitle));

                if (generation != renderGeneration)
                {
                    TryDeleteFile(tempPdfPath);
                    return;
                }

                tempPdfFiles.Add(tempPdfPath);
                currentTempPdfPath = tempPdfPath;
            }

            if (TryOpenInSystemViewer(currentTempPdfPath))
                pageInfoLabel.Text = "既定アプリでPDFを開きました。";
            else
                pageInfoLabel.Text = "既定アプリでPDFを開けませんでした。";
        }
        catch
        {
            if (generation == renderGeneration)
                pageInfoLabel.Text = "既定アプリ用のPDF生成に失敗しました。";
        }
        finally
        {
            if (generation == renderGeneration)
                openExternalButton.IsEnabled = true;
        }
    }

    private static bool TryOpenInSystemViewer(string filePath)
    {
        try
        {
            SystemFileLauncher.Open(filePath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private void RenderWordPreview(List<QQ> etoj, List<QQ> jtoe)
    {
        pagesPanel.Children.Clear();
        DisposeBitmaps();

        QuizDocumentModel model = FileExporter.BuildQuizDocument(etoj, jtoe, quizTitle);

        var sheetEntries = new List<(QuizSheetPage Sheet, bool IsAnswerSheet)>(model.Pages.Count * 2);
        foreach (var sheet in model.Pages)
            sheetEntries.Add((sheet, false));
        foreach (var sheet in model.Pages)
            sheetEntries.Add((sheet, true));

        for (int i = 0; i < sheetEntries.Count; i++)
        {
            var (sheet, isAnswerSheet) = sheetEntries[i];
            string caption = isAnswerSheet
                ? (model.ShowPageNumbers ? $"解答用紙 {sheet.PageNumber} / {sheet.TotalPages}" : "解答用紙")
                : (model.ShowPageNumbers ? $"問題用紙 {sheet.PageNumber} / {sheet.TotalPages}" : "問題用紙");

            pagesPanel.Children.Add(CreateWordSheetCard(model, sheet, isAnswerSheet, caption));

            if (i < sheetEntries.Count - 1)
            {
                pagesPanel.Children.Add(new TextBlock
                {
                    Text = "──────── 改ページ ────────",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#6B7280")),
                    FontSize = 11,
                });
            }
        }

        pageInfoLabel.Text = $"全 {sheetEntries.Count} ページ（問題 {model.Pages.Count}枚・解答 {model.Pages.Count}枚 / Wordプレビュー）";
        saveButton.IsEnabled = true;
    }

    private static Control CreateWordSheetCard(
        QuizDocumentModel model,
        QuizSheetPage sheet,
        bool isAnswerSheet,
        string captionText)
    {
        string pageTitle = isAnswerSheet ? $"{model.Title}（解答）" : model.Title;
        var answerRedBrush = new SolidColorBrush(Color.Parse($"#{FileExporter.AnswerRedHex}"));
        var lineBrush = new SolidColorBrush(Color.Parse("#6B7280"));

        // ヘッダー（タイトル・名前欄・点数欄）
        var titleBlock = new TextBlock
        {
            Text = pageTitle,
            FontSize = 17,
            FontWeight = FontWeight.Bold,
            Foreground = Brushes.Black,
            TextWrapping = TextWrapping.Wrap,
        };

        var metaLine = new TextBlock
        {
            Text = FileExporter.FormatHeaderMetaLine(model.TotalQuestions),
            FontSize = 11,
            Foreground = Brushes.Black,
            HorizontalAlignment = HorizontalAlignment.Right,
        };

        var headerBorder = new Border
        {
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(0, 0, 0, 8),
            Margin = new Thickness(0, 0, 0, 12),
            Child = new StackPanel
            {
                Spacing = 6,
                Children = { titleBlock, metaLine },
            },
        };

        var cardBody = new StackPanel
        {
            Children = { headerBorder },
        };

        // セクションごとに全幅見出し＋左右高さ揃えの横並び2カラム行
        for (int s = 0; s < sheet.Sections.Count; s++)
        {
            var section = sheet.Sections[s];

            cardBody.Children.Add(new TextBlock
            {
                Text = section.HeaderText,
                FontSize = 11.5,
                FontWeight = FontWeight.Bold,
                Foreground = Brushes.Black,
                Margin = new Thickness(0, s > 0 ? 14 : 2, 0, 8),
            });

            var rowsPanel = new StackPanel { Spacing = 16 };

            foreach (var rowData in section.Rows)
            {
                var rowGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,18,*"),
                };

                var leftCell = CreateWordQuestionCell(rowData.Left, isAnswerSheet, answerRedBrush, lineBrush);
                Grid.SetColumn(leftCell, 0);
                rowGrid.Children.Add(leftCell);

                if (rowData.Right != null)
                {
                    var rightCell = CreateWordQuestionCell(rowData.Right, isAnswerSheet, answerRedBrush, lineBrush);
                    Grid.SetColumn(rightCell, 2);
                    rowGrid.Children.Add(rightCell);
                }

                rowsPanel.Children.Add(rowGrid);
            }

            cardBody.Children.Add(rowsPanel);
        }

        // 複数枚のときのみページ番号
        if (model.ShowPageNumbers)
        {
            cardBody.Children.Add(new TextBlock
            {
                Text = $"{sheet.PageNumber} / {sheet.TotalPages}",
                FontSize = 10,
                Foreground = lineBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0),
            });
        }

        var pageCard = new Border
        {
            Width = 560,
            MinHeight = 420,
            Padding = new Thickness(28),
            Background = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.Parse("#CBD5E1")),
            BorderThickness = new Thickness(1),
            BoxShadow = new BoxShadows(new BoxShadow
            {
                OffsetX = 0,
                OffsetY = 2,
                Blur = 8,
                Color = Color.FromArgb(40, 0, 0, 0),
            }),
            Child = cardBody,
        };

        var caption = new TextBlock
        {
            Text = captionText,
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.Parse("#4B5563")),
            FontSize = 12,
        };

        return new StackPanel
        {
            Spacing = 6,
            Children = { pageCard, caption },
        };
    }

    private static Control CreateWordQuestionCell(
        QuizQuestionItem item,
        bool isAnswerSheet,
        IBrush answerRedBrush,
        IBrush lineBrush)
    {
        var questionText = new TextBlock
        {
            Text = $"{item.NumberInSection}. {item.Question}",
            FontSize = 11,
            Foreground = Brushes.Black,
            TextWrapping = TextWrapping.Wrap,
        };

        var answerSlot = new Border
        {
            Margin = new Thickness(10, 2, 0, 0),
            Padding = new Thickness(2, 0, 2, 2),
            MinHeight = 20,
            BorderBrush = lineBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new TextBlock
            {
                Text = isAnswerSheet ? item.Answer : string.Empty,
                FontSize = 11,
                Foreground = answerRedBrush,
                VerticalAlignment = VerticalAlignment.Bottom,
                TextWrapping = TextWrapping.Wrap,
            },
        };

        var cellGrid = new Grid
        {
            RowDefinitions = new RowDefinitions("*,Auto"),
            RowSpacing = 2,
        };
        Grid.SetRow(questionText, 0);
        Grid.SetRow(answerSlot, 1);
        cellGrid.Children.Add(questionText);
        cellGrid.Children.Add(answerSlot);

        return cellGrid;
    }

    private void CleanupResources()
    {
        DisposeBitmaps();

        foreach (string tempFile in tempPdfFiles)
            TryDeleteFile(tempFile);

        tempPdfFiles.Clear();
        currentTempPdfPath = null;
    }

    private void DisposeBitmaps()
    {
        foreach (var bitmap in ownedBitmaps)
            bitmap.Dispose();

        ownedBitmaps.Clear();
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // 外部ビューアが使用中の場合は無視する
        }
    }
}
