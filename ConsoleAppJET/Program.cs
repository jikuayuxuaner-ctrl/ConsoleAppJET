using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new QuizForm());
    }
}

public class QuizForm : Form
{
    private List<(string English, string Japanese)> words
        = new List<(string English, string Japanese)>();

    private Label fileLabel;
    private NumericUpDown EtoJBox;
    private NumericUpDown JtoEBox;
    private Button loadButton;
    private Button pdfButton;
    private Button wordButton;
    private Button InformationButton;
    public QuizForm()
    {
        // ウィンドウ設定
        Text = "JET";

        Icon = System.Drawing.Icon.ExtractAssociatedIcon(
            Application.ExecutablePath
        )!;
        Text = "JET";
        Size = new Size(1000, 740);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;

        // タイトル
        Label titleLabel = new Label();
        titleLabel.Text = "JET";
        titleLabel.Font = new Font("Yu Gothic UI", 24, FontStyle.Bold);
        titleLabel.Location = new Point(390, 40);
        titleLabel.Size = new Size(250, 80);
        Controls.Add(titleLabel);

        // ファイル読み込み
        loadButton = new Button();
        loadButton.Text = "text.file";
        loadButton.Location = new Point(410, 200);
        loadButton.Size = new Size(200, 35);
        loadButton.Click += LoadButton_Click;
        Controls.Add(loadButton);

        // ファイル名表示
        fileLabel = new Label();
        fileLabel.Text = "text.fileを選択してください";
        fileLabel.Location = new Point(315, 240);
        fileLabel.Size = new Size(400, 25);
        fileLabel.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(fileLabel);

        // 和訳の出題数
        Label ELabel = new Label();
        ELabel.Text = "和訳";
        ELabel.Location = new Point(350, 305);
        ELabel.Size = new Size(130, 25);
        Controls.Add(ELabel);

        EtoJBox = new NumericUpDown();
        EtoJBox.Location = new Point(550, 300);
        EtoJBox.Size = new Size(100, 30);
        EtoJBox.Minimum = 0;
        EtoJBox.Maximum = 1000;
        EtoJBox.Value = 10;
        Controls.Add(EtoJBox);

        // 英訳の出題数
        Label JLabel = new Label();
        JLabel.Text = "英訳";
        JLabel.Location = new Point(350, 355);
        JLabel.Size = new Size(130, 25);
        Controls.Add(JLabel);

        JtoEBox = new NumericUpDown();
        JtoEBox.Location = new Point(550, 350);
        JtoEBox.Size = new Size(100, 30);
        JtoEBox.Minimum = 0;
        JtoEBox.Maximum = 1000;
        JtoEBox.Value = 10;
        Controls.Add(JtoEBox);

        // PDF出力
        pdfButton = new Button();
        pdfButton.Text = "PDF出力";
        pdfButton.Location = new Point(160, 500);
        pdfButton.Size = new Size(260, 70);
        pdfButton.Click += PdfButton_Click;
        Controls.Add(pdfButton);

        // Word出力
        wordButton = new Button();
        wordButton.Text = "Word出力";
        wordButton.Location = new Point(560, 500);
        wordButton.Size = new Size(260, 70);
        wordButton.Click += WordButton_Click;
        Controls.Add(wordButton);

        // information
        InformationButton = new Button();
        InformationButton.Text = "App Info";
        InformationButton.Location = new Point(10, 10);
        InformationButton.Size = new Size(130, 35);
        InformationButton.Click += InformationButton_Click;
        Controls.Add(InformationButton);
    }

    // 単語ファイル読み込み
    private void LoadButton_Click(object? sender, EventArgs e)
    {
        using (OpenFileDialog dialog = new OpenFileDialog())
        {
            dialog.Filter = "テキストファイル (*.txt)|*.txt";
            dialog.Title = "text.fileを選択";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                words.Clear();

                string[] lines = File.ReadAllLines(
                    dialog.FileName,
                    System.Text.Encoding.UTF8
                );

                foreach (string line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    string[] parts = line.Split(',');

                    if (parts.Length != 2)
                        continue;

                    string English = parts[0].Trim();
                    string Japanese = parts[1].Trim();

                    if (English.Length == 0 || Japanese.Length == 0)
                        continue;

                    words.Add((English, Japanese));
                }

                fileLabel.Text =
                    Path.GetFileName(dialog.FileName)
                    + $"（{words.Count}単語）";

                if (words.Count == 0)
                {
                    MessageBox.Show(
                        "ER001:有効なデータがありません。",
                        "Error"
                    );
                }
                else
                {
                    MessageBox.Show(
                        $"{words.Count}単語を読み込みました。",
                        "読み込み完了"
                    );
                }
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "ER002:読み込みに失敗しました。",
                    "Error"
                );
            }
        }
    }

    // ランダムに問題を作成

    private (List<QQ> EtoJ,
             List<QQ> JtoE)? GenerateQuestions()
    {
        if (words.Count == 0)
        {
            MessageBox.Show(
                "ER003:textfileを読み込んでください",
                "Error"
            );
            return null;
        }

        int ECount = (int)EtoJBox.Value;
        int JCount = (int)JtoEBox.Value;

        int totalCount = ECount + JCount;

        if (totalCount == 0)
        {
            MessageBox.Show(
                "ER004:合計出題数を1問以上に定してください。",
                "Error"
            );
            return null;
        }

        if (totalCount > words.Count)
        {
            MessageBox.Show(
                $"ER005:指定合計出題数が {words.Count} 問を超えています。",
                "Error"
            );
            return null;
        }

        // 単語をランダムに選択（重複なし）
        List<(string English, string Japanese)> selectedWords =
            words.OrderBy(x => Random.Shared.Next())
                 .Take(totalCount)
                 .ToList();

        List<QQ> EtoJ = new List<QQ>();
        List<QQ> JtoE = new List<QQ>();

        // 和訳
        for (int i = 0; i < ECount; i++)
        {
            var word = selectedWords[i];

            EtoJ.Add(
                new QQ(word.English, word.Japanese)
            );
        }

        // 英訳
        for (int i = ECount; i < totalCount; i++)
        {
            var word = selectedWords[i];

            JtoE.Add(
                new QQ(word.Japanese, word.English)
            );
        }

        return (EtoJ, JtoE);
    }

    // PDF出力

    private void PdfButton_Click(object? sender, EventArgs e)
    {
        var result = GenerateQuestions();

        if (result == null)
            return;

        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Filter = "PDFファイル (*.pdf)|*.pdf";
            dialog.FileName = "";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                FileExporter.ExportPdf(
                    result.Value.EtoJ,
                    result.Value.JtoE,
                    dialog.FileName
                );

                MessageBox.Show("PDF出力に成功しました。");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "ER006:PDF出力に失敗しました。\n\n" + ex.ToString(),
                    "Error"
                );
            }
        }
    }

    // Word出力

    private void WordButton_Click(object? sender, EventArgs e)
    {
        var result = GenerateQuestions();

        if (result == null)
            return;

        using (SaveFileDialog dialog = new SaveFileDialog())
        {
            dialog.Filter = "Wordファイル (*.docx)|*.docx";
            dialog.FileName = "";

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                FileExporter.ExportWord(
                    result.Value.EtoJ,
                    result.Value.JtoE,
                    dialog.FileName
                );

                MessageBox.Show("Word出力に成功しました。");
            }
            catch (Exception)
            {
                MessageBox.Show(
                    "ER007:Word出力に失敗しました。",
                    "Error"
                );
            }
        }
    }

    //情報出力

    private void InformationButton_Click(object? sender, EventArgs e)
    {
        MessageBox.Show(
            "JETmaker ver.0.0.2 \n\n" +
            "Updated: 2026-12-05",
            "Informations"
        );
    }
}