using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace ConsoleAppJET;

public class MainWindow : Window
{
    private readonly List<(string English, string Japanese)> words = new();

    private readonly TextBlock fileLabel;
    private readonly NumericUpDown etoJBox;
    private readonly NumericUpDown jtoEBox;

    public MainWindow()
    {
        Title = "JET";
        Width = 1000;
        Height = 740;
        CanResize = false;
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
            await ShowMessageAsync(
                "Informations",
                "JETmaker ver.0.0.2\n\nUpdated: 2026-12-05");

        // タイトル
        var titleLabel = new TextBlock
        {
            Text = "JET",
            FontSize = 48,
            FontWeight = FontWeight.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        // ファイル読み込み
        var loadButton = new Button
        {
            Content = "text.file",
            Width = 200,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        loadButton.Click += LoadButton_Click;

        fileLabel = new TextBlock
        {
            Text = "text.fileを選択してください",
            HorizontalAlignment = HorizontalAlignment.Center,
        };

        // 出題数
        etoJBox = CreateCountBox();
        jtoEBox = CreateCountBox();

        var countGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("120,20,120"),
            RowDefinitions = new RowDefinitions("Auto,Auto"),
            HorizontalAlignment = HorizontalAlignment.Center,
            RowSpacing = 15,
        };
        AddToGrid(countGrid, new TextBlock { Text = "和訳", VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        AddToGrid(countGrid, etoJBox, 0, 2);
        AddToGrid(countGrid, new TextBlock { Text = "英訳", VerticalAlignment = VerticalAlignment.Center }, 1, 0);
        AddToGrid(countGrid, jtoEBox, 1, 2);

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
            Spacing = 25,
            Margin = new Thickness(0, 40, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            Children = { titleLabel, loadButton, fileLabel, countGrid, exportPanel },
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

    // 単語ファイル読み込み
    private async void LoadButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "text.fileを選択",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("テキストファイル (*.txt)") { Patterns = new[] { "*.txt" } },
            },
        });

        if (files.Count == 0)
            return;

        try
        {
            words.Clear();

            await using var stream = await files[0].OpenReadAsync();
            using var reader = new StreamReader(stream, System.Text.Encoding.UTF8);

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                string[] parts = line.Split(',');

                if (parts.Length != 2)
                    continue;

                string english = parts[0].Trim();
                string japanese = parts[1].Trim();

                if (english.Length == 0 || japanese.Length == 0)
                    continue;

                words.Add((english, japanese));
            }

            fileLabel.Text = $"{files[0].Name}（{words.Count}単語）";

            if (words.Count == 0)
                await ShowMessageAsync("Error", "ER001:有効なデータがありません。");
            else
                await ShowMessageAsync("読み込み完了", $"{words.Count}単語を読み込みました。");
        }
        catch (Exception)
        {
            await ShowMessageAsync("Error", "ER002:読み込みに失敗しました。");
        }
    }

    // ランダムに問題を作成
    private async Task<(List<QQ> EtoJ, List<QQ> JtoE)?> GenerateQuestionsAsync()
    {
        if (words.Count == 0)
        {
            await ShowMessageAsync("Error", "ER003:textfileを読み込んでください");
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

        // 単語をランダムに選択（重複なし）
        var selected = words.OrderBy(_ => Random.Shared.Next())
                            .Take(totalCount)
                            .ToList();

        var etoj = new List<QQ>();
        var jtoe = new List<QQ>();

        for (int i = 0; i < eCount; i++)
            etoj.Add(new QQ(selected[i].English, selected[i].Japanese));

        for (int i = eCount; i < totalCount; i++)
            jtoe.Add(new QQ(selected[i].Japanese, selected[i].English));

        return (etoj, jtoe);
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
        var result = await GenerateQuestionsAsync();
        if (result == null)
            return;

        string? path = await PickSavePathAsync("PDFファイル (*.pdf)", "*.pdf", "pdf");
        if (path == null)
            return;

        try
        {
            await Task.Run(() => FileExporter.ExportPdf(result.Value.EtoJ, result.Value.JtoE, path));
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
        var result = await GenerateQuestionsAsync();
        if (result == null)
            return;

        string? path = await PickSavePathAsync("Wordファイル (*.docx)", "*.docx", "docx");
        if (path == null)
            return;

        try
        {
            await Task.Run(() => FileExporter.ExportWord(result.Value.EtoJ, result.Value.JtoE, path));
            await ShowMessageAsync("JET", "Word出力に成功しました。");
        }
        catch (Exception)
        {
            await ShowMessageAsync("Error", "ER007:Word出力に失敗しました。");
        }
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
