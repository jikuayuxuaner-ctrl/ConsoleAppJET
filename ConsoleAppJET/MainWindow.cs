using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace ConsoleAppJET;

public class MainWindow : Window
{
    private readonly List<(string English, string Japanese)> words = new();
    private readonly List<string> loadedFileNames = new();

    private readonly TextBlock fileLabel;
    private readonly TextBox titleBox;
    private readonly NumericUpDown etoJBox;
    private readonly NumericUpDown jtoEBox;

    public MainWindow()
    {
        Title = "JET";
        Width = 750;
        Height = 555;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        try
        {
            Icon = new WindowIcon(
                Avalonia.Platform.AssetLoader.Open(
                    new Uri("avares://JET/JETtool.ico")));
        }
        catch
        {
            // アイコンが読めなくても動作に支障はない
        }

        // App Info
        var infoButton = new Button
        {
            Content = "App Info",
            Width = 130,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(10),
        };
        infoButton.Click += async (_, _) =>
            await ShowAppInfoDialogAsync();

        // タイトル
        var titleLabel = new TextBlock
        {
            Text = "JET",
            FontSize = 48,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        // ファイル読み込み（複数選択・追加読み込み対応）
        var loadButton = new Button
        {
            Content = "ファイルを選択",
            Width = 170,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        loadButton.Click += async (_, _) => await LoadFilesAsync(append: false);

        var addFilesButton = new Button
        {
            Content = "ファイルを追加",
            Width = 150,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        addFilesButton.Click += async (_, _) => await LoadFilesAsync(append: true);

        var fileButtonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 12,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { loadButton, addFilesButton },
        };

        fileLabel = new TextBlock
        {
            Text = WordParser.FormatLoadedFilesSummary(loadedFileNames, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        // タイトル・出題数
        titleBox = new TextBox
        {
            Text = FileExporter.DefaultTitle,
            Watermark = FileExporter.DefaultTitle,
            Width = 220,
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        etoJBox = CreateCountBox();
        jtoEBox = CreateCountBox();

        var countGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("100,20,220"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto"),
            HorizontalAlignment = HorizontalAlignment.Center,
            RowSpacing = 12,
        };
        AddToGrid(countGrid, new TextBlock { Text = "タイトル", VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        AddToGrid(countGrid, titleBox, 0, 2);
        AddToGrid(countGrid, new TextBlock { Text = "和訳", VerticalAlignment = VerticalAlignment.Center }, 1, 0);
        AddToGrid(countGrid, etoJBox, 1, 2);
        AddToGrid(countGrid, new TextBlock { Text = "英訳", VerticalAlignment = VerticalAlignment.Center }, 2, 0);
        AddToGrid(countGrid, jtoEBox, 2, 2);

        // 出力ボタン
        var pdfButton = CreateExportButton("PDF出力");
        pdfButton.Click += PdfButton_Click;

        var wordButton = CreateExportButton("Word出力");
        wordButton.Click += WordButton_Click;

        var exportPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 60,
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { pdfButton, wordButton },
        };

        var mainPanel = new StackPanel
        {
            Spacing = 20,
            Margin = new Thickness(0, 32, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { titleLabel, fileButtonPanel, fileLabel, countGrid, exportPanel },
        };

        Content = new Grid { Children = { mainPanel, infoButton } };
    }

    private static NumericUpDown CreateCountBox() => new()
    {
        Minimum = 0,
        Maximum = 1000,
        Value = 10,
        FormatString = "0",
        Width = 120,
        HorizontalAlignment = HorizontalAlignment.Left,
    };

    private static Button CreateExportButton(string text) => new()
    {
        Content = text,
        Width = 260,
        Height = 70,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
    };

    private static void AddToGrid(Grid grid, Control control, int row, int column)
    {
        Grid.SetRow(control, row);
        Grid.SetColumn(control, column);
        grid.Children.Add(control);
    }

    // 単語ファイル読み込み（複数選択・追加読み込み対応、text / Word）
    private async Task LoadFilesAsync(bool append)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = append ? "追加する単語ファイルを選択（複数選択可）" : "単語ファイルを選択（複数選択可）",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("対応ファイル (*.txt, *.docx)") { Patterns = new[] { "*.txt", "*.docx" } },
                new FilePickerFileType("Wordファイル (*.docx)") { Patterns = new[] { "*.docx" } },
                new FilePickerFileType("テキストファイル (*.txt)") { Patterns = new[] { "*.txt" } },
            },
        });

        if (files.Count == 0)
            return;

        try
        {
            var newlyLoaded = new List<(string English, string Japanese)>();

            foreach (var file in files)
            {
                await using var stream = await file.OpenReadAsync();
                newlyLoaded.AddRange(await WordParser.ParseFileAsync(stream, file.Name));
            }

            if (!append)
            {
                words.Clear();
                loadedFileNames.Clear();
            }

            if (newlyLoaded.Count == 0)
            {
                if (!append)
                    fileLabel.Text = WordParser.FormatLoadedFilesSummary(files.Select(f => f.Name).ToList(), 0);

                await ShowMessageAsync("Error", "ER001:有効なデータがありません。");
                return;
            }

            var (addedWords, skippedCount) = WordParser.MergeUniqueByEnglish(words, newlyLoaded);

            words.AddRange(addedWords);
            loadedFileNames.AddRange(files.Select(f => f.Name));
            fileLabel.Text = WordParser.FormatLoadedFilesSummary(loadedFileNames, words.Count);

            string duplicateNote = skippedCount > 0
                ? $"\n（英単語が完全一致した {skippedCount}件を除外しました）"
                : string.Empty;

            string message = append
                ? addedWords.Count == 0
                    ? $"新しく追加された単語はありませんでした（合計 {words.Count}単語）。{duplicateNote}"
                    : $"{files.Count}ファイルから {addedWords.Count}単語を追加しました（合計 {words.Count}単語）。{duplicateNote}"
                : files.Count > 1
                    ? $"{files.Count}ファイルから合計 {words.Count}単語を読み込みました。{duplicateNote}"
                    : $"{words.Count}単語を読み込みました。{duplicateNote}";

            await ShowMessageAsync("読み込み完了", message);
        }
        catch (Exception)
        {
            await ShowMessageAsync("Error", "ER002:読み込みに失敗しました。");
        }
    }

    // 出題数を検証して取得
    private async Task<(int ECount, int JCount)?> ValidateQuestionCountsAsync()
    {
        if (words.Count == 0)
        {
            await ShowMessageAsync("Error", "ER003:単語ファイル（text / Word）を読み込んでください");
            return null;
        }

        int eCount = (int)(etoJBox.Value ?? 0);
        int jCount = (int)(jtoEBox.Value ?? 0);
        int totalCount = eCount + jCount;

        if (totalCount == 0)
        {
            await ShowMessageAsync("Error", "ER004:合計出題数を1問以上に設定してください。");
            return null;
        }

        if (totalCount > words.Count)
        {
            await ShowMessageAsync("Error", $"ER005:指定合計出題数が {words.Count} 問を超えています。");
            return null;
        }

        return (eCount, jCount);
    }

    // プレビューを表示し、保存確定された問題セットとタイトルを返す
    private async Task<(List<QQ> EtoJ, List<QQ> JtoE, string Title)?> PreviewAndConfirmQuestionsAsync(ExportFormat format)
    {
        var counts = await ValidateQuestionCountsAsync();
        if (counts == null)
            return null;

        int eCount = counts.Value.ECount;
        int jCount = counts.Value.JCount;
        string title = FileExporter.ResolveTitle(titleBox.Text);

        var initial = QuestionGenerator.Generate(words, eCount, jCount);
        var previewWindow = new PreviewWindow(
            format,
            title,
            initial,
            () => QuestionGenerator.Generate(words, eCount, jCount));

        bool confirmed = await previewWindow.ShowDialog<bool>(this);
        if (!confirmed)
            return null;

        return (previewWindow.SelectedQuestions.EtoJ, previewWindow.SelectedQuestions.JtoE, title);
    }

    private async Task<string?> PickSavePathAsync(string typeName, string pattern, string defaultExt)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            FileTypeChoices = new[]
            {
                new FilePickerFileType(typeName) { Patterns = new[] { pattern } },
            },
            DefaultExtension = defaultExt,
            ShowOverwritePrompt = true,
        });

        return file?.TryGetLocalPath();
    }

    // PDF出力
    private async void PdfButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var result = await PreviewAndConfirmQuestionsAsync(ExportFormat.Pdf);
        if (result == null)
            return;

        string? path = await PickSavePathAsync("PDFファイル (*.pdf)", "*.pdf", "pdf");
        if (path == null)
            return;

        try
        {
            await Task.Run(() => FileExporter.ExportPdf(result.Value.EtoJ, result.Value.JtoE, path, result.Value.Title));
            await ShowMessageAsync("JET", "PDF出力に成功しました。");
        }
        catch (Exception ex)
        {
            await ShowMessageAsync("Error", "ER006:PDF出力に失敗しました。\n\n" + ex);
        }
    }

    // Word出力
    private async void WordButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var result = await PreviewAndConfirmQuestionsAsync(ExportFormat.Word);
        if (result == null)
            return;

        string? path = await PickSavePathAsync("Wordファイル (*.docx)", "*.docx", "docx");
        if (path == null)
            return;

        try
        {
            await Task.Run(() => FileExporter.ExportWord(result.Value.EtoJ, result.Value.JtoE, path, result.Value.Title));
            await ShowMessageAsync("JET", "Word出力に成功しました。");
        }
        catch (Exception)
        {
            await ShowMessageAsync("Error", "ER007:Word出力に失敗しました。");
        }
    }

    // App Info ダイアログ（折りたたみ可能な Update Info / Detailed Info 付き）
    private Task ShowAppInfoDialogAsync()
    {
        var okButton = new Button
        {
            Content = "OK",
            Width = 80,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            IsDefault = true,
            IsCancel = true,
        };

        var updateInfoExpander = new Expander
        {
            Header = "Update Info",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsExpanded = false,
            Content = new TextBlock
            {
                Text = AppInfo.UpdateInfoText,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20,
            },
        };

        var pastVersionExpander = new Expander
        {
            Header = "Past Version",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsExpanded = false,
            Content = new TextBlock
            {
                Text = AppInfo.DetailedInfoText,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 20,
            },
        };

        var scrollContent = new ScrollViewer
        {
            MaxHeight = 400,
            Content = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = AppInfo.DisplayText, TextWrapping = TextWrapping.Wrap },
                    updateInfoExpander,
                    pastVersionExpander,
                },
            },
        };

        var dialog = new Window
        {
            Title = "Informations",
            Width = 460,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 16,
                Children = { scrollContent, okButton },
            },
        };
        okButton.Click += (_, _) => dialog.Close();

        return dialog.ShowDialog(this);
    }

    // MessageBox 代替
    private Task ShowMessageAsync(string title, string message)
    {
        var okButton = new Button
        {
            Content = "OK",
            Width = 80,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        var dialog = new Window
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Spacing = 20,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    okButton,
                },
            },
        };
        okButton.Click += (_, _) => dialog.Close();

        return dialog.ShowDialog(this);
    }
}
