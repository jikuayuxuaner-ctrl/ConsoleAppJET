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
        (List<QQ> EtoJ, List<QQ> JtoE) initialQuestions,
        Func<(List<QQ> EtoJ, List<QQ> JtoE)> regenerateQuestions)
    {
        this.format = format;
        this.regenerateQuestions = regenerateQuestions;
        SelectedQuestions = initialQuestions;

        string formatName = format == ExportFormat.Pdf ? "PDF" : "Word";

        Title = $"{formatName}出力 プレビュー";
        Width = 760;
        Height = 820;
        MinWidth = 520;
        MinHeight = 480;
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
            Width = 100,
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
            Margin = new Thickness(16, 12),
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
            Spacing = 24,
            Margin = new Thickness(24),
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
            Margin = new Thickness(16, 12),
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

        summaryLabel.Text = $"和訳 {etoj.Count}問 / 英訳 {jtoe.Count}問（計 {etoj.Count + jtoe.Count}問）";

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
                FileExporter.RenderPdfPreviewImages(etoj, jtoe));

            if (generation != renderGeneration)
                return;

            pagesPanel.Children.Clear();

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
                        MaxWidth = 660,
                        Stretch = Stretch.Uniform,
                    },
                };

                var caption = new TextBlock
                {
                    Text = $"ページ {i + 1} / {imageBytesList.Count}",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#4B5563")),
                    FontSize = 12,
                };

                pagesPanel.Children.Add(new StackPanel
                {
                    Spacing = 8,
                    Children = { pageCard, caption },
                });
            }

            pageInfoLabel.Text = $"全 {imageBytesList.Count} ページ（A4 PDFプレビュー）";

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
                MaxWidth = 600,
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

                await Task.Run(() => FileExporter.ExportPdf(etoj, jtoe, tempPdfPath));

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

        WordPreviewDocument doc = FileExporter.BuildWordPreview(etoj, jtoe);

        pagesPanel.Children.Add(CreateWordPageCard(doc.QuestionPage, "問題ページ"));
        pagesPanel.Children.Add(new TextBlock
        {
            Text = "──────── 改ページ ────────",
            HorizontalAlignment = HorizontalAlignment.Center,
            Foreground = new SolidColorBrush(Color.Parse("#6B7280")),
            FontSize = 12,
        });
        pagesPanel.Children.Add(CreateWordPageCard(doc.AnswerPage, "解答ページ"));

        pageInfoLabel.Text = "問題・解答（改ページ区切り / Wordプレビュー）";
        saveButton.IsEnabled = true;
    }

    private static Control CreateWordPageCard(
        IReadOnlyList<WordPreviewParagraph> paragraphs,
        string captionText)
    {
        var contentPanel = new StackPanel { Spacing = 8 };

        for (int i = 0; i < paragraphs.Count; i++)
        {
            var paragraph = paragraphs[i];
            var textBlock = new TextBlock
            {
                Text = paragraph.Text,
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.Black,
            };

            switch (paragraph.Kind)
            {
                case PreviewParagraphKind.Title:
                    textBlock.FontSize = 20;
                    textBlock.FontWeight = FontWeight.Bold;
                    textBlock.Margin = new Thickness(0, 0, 0, 8);
                    break;
                case PreviewParagraphKind.Heading:
                    textBlock.FontSize = 15;
                    textBlock.FontWeight = FontWeight.Bold;
                    textBlock.Margin = i > 0 ? new Thickness(0, 12, 0, 2) : new Thickness(0, 0, 0, 2);
                    break;
                default:
                    textBlock.FontSize = 12;
                    break;
            }

            contentPanel.Children.Add(textBlock);
        }

        var pageCard = new Border
        {
            Width = 640,
            MinHeight = 360,
            Padding = new Thickness(40),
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
            Child = contentPanel,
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
            Spacing = 8,
            Children = { pageCard, caption },
        };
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
