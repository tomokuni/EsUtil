using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Ui.WinForms.TextRecognition.Sample.Views;

/// <summary>画像を読み込み、文字認識と重ね表示をコントロールへ任せるサンプル（WinForms 版）。</summary>
public sealed class MainForm : Form
{
    private readonly TextRecognitionControl _overlay = new() { Dock = DockStyle.Fill };
    private readonly TextBox _text = new() { Multiline = true, ReadOnly = true, Dock = DockStyle.Bottom, Height = 120 };
    private readonly Label _status = new() { Text = "画像を引数で指定してください。", AutoSize = true };
    private readonly EsReadOnlyBitmap? _source;

    /// <summary>サンプルのウィンドウを作る。</summary>
    /// <param name="imagePath">画像のパス（無い場合は null）。</param>
    private MainForm(string? imagePath)
    {
        Text = "TextRecognition サンプル（WinForms）";
        Width = 900;
        Height = 700;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40 };
        var recognize = new Button { Text = "文字認識", AutoSize = true };
        recognize.Click += async (_, _) => await RecognizeAsync();
        var selectAll = new Button { Text = "全選択", AutoSize = true };
        selectAll.Click += (_, _) => { _overlay.SelectAll(); UpdateText(); };
        panel.Controls.AddRange([recognize, selectAll, _status]);

        _overlay.Changed += (_, _) => UpdateText();
        Controls.Add(_overlay);
        Controls.Add(_text);
        Controls.Add(panel);

        if (imagePath is not null)
        {
            _source = EsReadOnlyBitmap.Load(imagePath);
            _overlay.Source = _source;
            _overlay.SourceBounds = new EsRect(0, 0, _source.Width, _source.Height);
            _status.Text = $"エンジン: {_overlay.ActiveEngineName}（{_source.Width}x{_source.Height}）";
        }
    }

    /// <summary>サンプルのウィンドウを作る。</summary>
    /// <param name="args">起動引数（先頭が画像のパス）。</param>
    /// <returns>ウィンドウ。</returns>
    public static MainForm Create(string[] args)
        => new(args.Length > 0 && File.Exists(args[0]) ? args[0] : null);

    /// <summary>文字認識を実行する。</summary>
    private async Task RecognizeAsync()
    {
        if (!_overlay.IsAvailable)
        {
            _status.Text = "文字認識を利用できません（Windows の OCR 言語が必要です）";
            return;
        }

        _status.Text = "認識しています...";
        try
        {
            var document = await _overlay.RecognizeAsync();
            _status.Text = document is null
                ? "認識できませんでした"
                : $"エンジン: {_overlay.ActiveEngineName} / {document.Lines.Length} 行";
        }
        catch (InvalidOperationException ex)
        {
            // 画像を読み込まずに押した場合（利用者の操作であり障害ではない）
            _status.Text = $"画像が読み込まれていません: {ex.Message}";
        }

        UpdateText();
    }

    /// <summary>取得した文字列を画面へ反映する。</summary>
    private void UpdateText() => _text.Text = _overlay.GetText();
}