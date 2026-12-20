using Avalonia.Controls;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.AvaloniaUI.Annotation.Sample.Imaging;
using EsUtil.Ui.AvaloniaUI.SampleKit;
using Microsoft.Extensions.Logging;
using EsUtil.Feature.Annotation.Core.Defaults;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.StyledText;
using EsUtil.Ui.AvaloniaUI.ColorSelector;
using EsUtil.Feature.StyledText.Core.Defaults;
using EsUtil.Feature.StyledText.Presenter.Formatting;
using EsUtil.Platform.Core.Palette;

namespace EsUtil.Ui.AvaloniaUI.Annotation.Sample.Views;

/// <summary>注釈の動作確認ウィンドウ。</summary>
/// <remarks>
/// <b>確認できること</b>: 枠線・吹き出しの追加と編集・選択とハンドル・しっぽの移動・本文のその場編集・文字単位の書式・元に戻す。<br/>
/// 画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 画像 / 右下: ログ）を使う。
/// </remarks>
public sealed class MainWindow : Window
{
    /// <summary>生成した画像（コントロールが参照するため保持する）。</summary>
    private readonly EsBitmap _image = TestImageFactory.Create();

    /// <summary>コントロールへ渡す読み取り専用の画像（元画像の画素を共有する）。</summary>
    private readonly EsReadOnlyBitmap _source;

    /// <summary>ログ（Serilog + 非同期表示）。</summary>
    private readonly SampleLogging _logging = new();

    /// <summary>差し替え用の画像（押すたびに作ると解放されないため保持する）。</summary>
    private static EsReadOnlyBitmap? s_replacedImage;

    /// <summary>状態の表示。</summary>
    private readonly TextBlock _status = new() { Text = "枠線か吹き出しをクリックして選択します。" };

    /// <summary>注釈ファイルを書き出す元画像のパス（保存と読み込みで同じパスを使う）。</summary>
    private static readonly string s_imagePath =
        Path.Combine(Path.GetTempPath(), "esutil-annotation-sample.png");

    /// <summary>選択枠の色の既定値（透明。 色を選ぶまで選択枠は見えない）。</summary>
    private const string DefaultSelectionColor = "#00000000";

    /// <summary>選択枠の色を選ぶ ColorSelector（「既定に戻す」で値を書き戻すために保持する）。</summary>
    private ColorSelectorControl? _selectionSelector;

    /// <summary>ウィンドウを初期化する。</summary>
    public MainWindow()
    {
        Title = "Annotation サンプル (AvaloniaUI)";

        var logger = _logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var editor = new AnnotationEditorPanel { Width = _image.Width, Height = _image.Height };
        var layer = editor.Layer;
        layer.Logger = logger;
        layer.LogPrefix = "[Annotation]";

        // 画像と文書を設定する（注釈の座標は元画像ピクセル）
        _image.SetReadOnly();
        _source = EsReadOnlyBitmap.FromBitmap(_image);
        layer.Source = _source;
        layer.SourcePixelWidth = _image.Width;
        layer.SourcePixelHeight = _image.Height;

        var core = layer.Core;
        var document = core.CreateDocument(_image.Width, _image.Height, "sample.png");
        document = document.Add(core.CreateFrame(document, new EsRect(60, 60, 340, 220)));
        document = document.Add(core.CreateBubble(
            document,
            new EsRect(520, 340, 380, 170),
            new RichText([
                new TextRun("ここが重要です。", TextDefaults.DefaultStyle),
                new TextRun("文字単位の書式", TextDefaults.DefaultStyle with { IsBold = true, Color = System.Drawing.Color.FromArgb(255, 200, 0, 0) }),
                new TextRun("は右クリックで編集できます。", TextDefaults.DefaultStyle),
            ]),
            tail: new BubbleTail(new EsPoint(430, 200), BubbleEdge.Top, 0.3, 26)));

        // 見た目の確認用（角丸・塗り・しっぽの辺が注釈ごとに保たれること）
        var accent = AnnotationDraftDefaults.Default with
        {
            BubbleAppearance = AnnotationDefaults.BubbleAppearance with
            {
                Border = System.Drawing.Color.FromArgb(255, 30, 90, 200),
                BorderThickness = 2,
                Fill = System.Drawing.Color.FromArgb(255, 235, 245, 255),
                CornerRadius = 18,
            },
        };
        document = document.Add(core.CreateBubble(
            document,
            new EsRect(80, 420, 300, 150),
            new RichText([new TextRun("角丸・塗り・しっぽ（右辺）", accent.TextStyle)]),
            accent,
            tail: new BubbleTail(new EsPoint(430, 495), BubbleEdge.Right, 0.5, 20)));
        layer.Document = document;

        var defaults = layer.DraftDefaults;

        // ── プロパティ設定（対象コントロールの公開プロパティ。 並びは他 UI と共通） ──
        var properties = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Slider("表示倍率", 1.0, 0.5, 4.0, 0.25, true, ApplyZoom),
                SampleSettings.Slider("行間の倍率", AnnotationPresenter.LineHeightFactorDefault, 1.0, 2.0, 0.05, true,
                    value => layer.LineHeightFactor = value),
                SampleSettings.Slider("選択枠の枠線の太さ", MarqueeAppearance.Default.BorderThickness, 1, 8, 1, true,
                    value => layer.SelectionAppearance = layer.SelectionAppearance with { BorderThickness = value }),
                SampleSettings.Slider("ハンドルの大きさ", MarqueeOptions.Default.HandleSize, 6, 24, 2, true,
                    value => layer.HandleSize = value),
                SampleSettings.Slider("ハンドルの枠線の太さ", MarqueeOptions.Default.HandleBorderThickness, 1, 6, 0.5, true,
                    value => layer.HandleBorderThickness = value),
                SelectionColorRow(),
                SampleSettings.Slider("枠線の太さ", defaults.FrameAppearance.BorderThickness, 1, 16, 1, true,
                    value => ApplyDraft(draft => draft with { FrameAppearance = draft.FrameAppearance with { BorderThickness = value } })),
                SampleSettings.Slider("本文の文字サイズ", defaults.TextStyle.FontSize, 8, 96, 1, true,
                    value => ApplyDraft(draft => draft with { TextStyle = draft.TextStyle with { FontSize = value } })),
                SampleSettings.Text("ログ接頭辞", "[Annotation]", value => layer.LogPrefix = value),
                SampleSettings.Check("編集中に書式バーを自動表示", true, value => editor.ShowFormatBarWhileEditing = value),
                SampleSettings.Check("書式バー: 太字", true, value => UpdateItems(items => items with { ShowBold = value })),
                SampleSettings.Check("書式バー: 斜体", true, value => UpdateItems(items => items with { ShowItalic = value })),
                SampleSettings.Check("書式バー: 下線", true, value => UpdateItems(items => items with { ShowUnderline = value })),
                SampleSettings.Check("書式バー: 取り消し線", true, value => UpdateItems(items => items with { ShowStrike = value })),
                SampleSettings.Check("書式バー: 色", true, value => UpdateItems(items => items with { ShowColor = value })),
                SampleSettings.Check("書式バー: 文字サイズ", true, value => UpdateItems(items => items with { ShowFontSize = value })),
                SampleSettings.Check("書式バー: フォント名", true, value => UpdateItems(items => items with { ShowFont = value })),
                SampleSettings.Choice("色の表記", ["色名 + 不透明度", "カラーコード"], 0, index =>
                    editor.ColorTextFormat = index == 1 ? ColorTextFormat.HexCode : ColorTextFormat.NameWithAlpha),
                SampleSettings.Check("画像を表示", true, value => layer.ShowImage = value),
            },
        };

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.Buttons(
                    ("枠線を追加", () => AddFrame()),
                    ("吹き出しを追加", () => AddBubble()),
                    ("本文を編集", () => layer.TryBeginEdit()),
                    ("元に戻す", () => layer.TryUndo()),
                    ("やり直す", () => layer.TryRedo()),
                    ("最前面へ", () => layer.TryBringSelectedToFront()),
                    ("最背面へ", () => layer.TrySendSelectedToBack()),
                    ("本文を差し替える", () => layer.TrySetSelectedText("差し替えた本文")),
                    ("選択を解除", () => layer.ClearSelection()),
                    ("注釈を保存", () => SaveAnnotations()),
                    ("注釈を読み込む", () => LoadAnnotations()),
                    ("削除", () => layer.TryDeleteSelected())),
                SampleSettings.Buttons(
                    ("枠線を追加（位置指定）", () => layer.AddFrameAt(new EsPoint(160, 160))),
                    ("吹き出しを追加（位置指定）", () => layer.AddBubbleAt(new EsPoint(260, 120)))),
                SampleSettings.Buttons(
                    ("選択の書式を太字に", () => layer.TryApplyStyle(layer.SelectedTextStyle with { IsBold = true })),
                    ("選択の太字を切替", () => layer.TryTransformStyle(static style => style with { IsBold = !style.IsBold })),
                    ("本文の 0〜5 を選択", () => layer.Select(0, 5))),
                SampleSettings.Buttons(
                    ("本文の余白を 12 に", () => layer.TrySetSelectedBodyPadding(12)),
                    ("しっぽの幅を 30 に", () => layer.TryTransformSelectedTail(static tail => tail with { Width = 30 })),
                    ("外観の枠線を 3 に", () => layer.TryTransformSelectedAppearance(static appearance => appearance with { BorderThickness = 3 }))),
                SampleSettings.Buttons(
                    ("しっぽの辺を自動に", () => layer.TryTransformSelectedTail(static tail => tail with { BaseEdge = BubbleEdge.Auto })),
                    ("しっぽの辺を下に", () => layer.TryTransformSelectedTail(static tail => tail with { BaseEdge = BubbleEdge.Bottom })),
                    ("選択枠の色を既定に", ClearSelectionColor)),
                SampleSettings.Buttons(
                    ("外観パネルを表示", () => layer.ShowStyleEditor()),
                    ("外観パネルを閉じる", () => editor.CloseStylePanel()),
                    ("選択をコピー", () => _ = editor.TryCopyTextSelectionAsync())),
                SampleSettings.Buttons(
                    ("切り取り", () => _ = editor.TryCutTextSelectionAsync()),
                    ("貼り付け", () => editor.PasteText()),
                    ("再描画を要求", () => layer.InvalidateRender())),
                SampleSettings.Buttons(
                    ("合成画像を保存", () => SaveComposed()),
                    ("当たり判定（位置 200,200）", () => ShowHitTest()),
                    ("破棄済みの画像を設定", () => SetDisposedSource()),
                    ("画像を差し替える（注釈を消す）", () => ReplaceImage())),
            },
        };

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                SampleSettings.LogLevel(_logging),
                new TextBlock { Text = "ダブルクリック: 本文の編集 / 右クリック: 外観と重なり順\n四隅と辺: サイズ変更 / しっぽの先端: 移動" },
                _status,
                SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))),
            },
        };

        layer.SelectionChanged += (_, _) => UpdateStatus();
        layer.DocumentChanged += (_, _) => UpdateStatus();

        // プレビューへの操作の受け渡しはホストの仕事（サンプルは渡された操作と位置を状態へ出す）
        layer.PreviewGestureRequested += (_, e) =>
            _status.Text = $"プレビューへ渡す: {e.Gesture} 位置=({e.X:0.#}, {e.Y:0.#}) 回数={e.ClickCount}";

        // 追加メニューの表示はホストの仕事（サンプルは要求された位置を状態へ出す）
        layer.AddMenuRequested += (_, e) =>
            _status.Text = $"追加メニュー: ({e.X:0.#}, {e.Y:0.#})";
        UpdateStatus();

        var content = new ScrollViewer
        {
            Content = new Canvas { Children = { editor } },
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
        };

        var log = new SampleLogPanel(_logging.Buffer);
        var window = SampleShell.Create(Title, properties, methods, samples, content, log);
        Content = window.Content;
        Title = window.Title;
        Width = window.Width;
        Height = window.Height;
        MinWidth = window.MinWidth;
        MinHeight = window.MinHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Closed += (_, _) =>
        {
            _logging.Dispose();
            _source.Dispose();
            _image.Dispose();
        };

        return;

        // プレビューの表示倍率を変える（画像の表示矩形をレイヤーへ渡し、注釈を画像と一緒に拡大・縮小する）
        void ApplyZoom(double zoom)
        {
            editor.Width = _image.Width * zoom;
            editor.Height = _image.Height * zoom;
            layer.PreviewImageRect = new EsRect(0, 0, editor.Width, editor.Height);
        }

        // 破棄済みの画像を渡しても落ちないことを確かめる（描画は画像なしとして扱う）
        void SetDisposedSource()
        {
            var disposed = EsReadOnlyBitmap.Create(320, 240);
            disposed.Dispose();
            layer.Source = disposed;
            _status.Text = "破棄済みの画像を設定しました。";
        }

        // 画像を差し替える（前の画像の注釈は残さない）
        void ReplaceImage()
        {
            s_replacedImage?.Dispose();
            s_replacedImage = EsReadOnlyBitmap.Create(_image.Width / 2, _image.Height / 2);
            layer.Source = s_replacedImage;
            layer.SourcePixelWidth = s_replacedImage.Width;
            layer.SourcePixelHeight = s_replacedImage.Height;
            layer.Document = core.CreateDocument(s_replacedImage.Width, s_replacedImage.Height, "replaced.png");
            _status.Text = $"画像を差し替えました。 注釈={layer.Document.Items.Length} 件";
        }

        // 新規作成時の既定値を変える（既存の注釈は変わらない）
        void ApplyDraft(Func<AnnotationDraftDefaults, AnnotationDraftDefaults> update)
        {
            defaults = update(defaults);
            layer.DraftDefaults = defaults;
        }

        // 選択枠とハンドルの色を変える（注釈ごとの外観とは別。 ハンドルの塗りは白のまま）
        void ApplySelectionColor(System.Drawing.Color color)
        {
            layer.SelectionAppearance = layer.SelectionAppearance with
            {
                BorderColor = color,
                HandleBorderColor = color,
            };
        }

        // 色の選択を ColorSelector で行う（代表色と「Picker」のタブを出す）
        Control SelectionColorRow()
        {
            var selector = new ColorSelectorControl
            {
                SelectedColor = DefaultSelectionColor,
                Width = SampleSettings.EditorWidth,
                Logger = logger,
                LogPrefix = "[ColorSelector]",
            };
            AnnotationPalette.Configure(selector, showPicker: true);
            selector.SelectedColorChanged += (_, _) =>
            {
                if (EsUtil.Platform.Core.Imaging.DrawingColorExtensions.TryParseHexText(selector.SelectedColor, out var color))
                {
                    ApplySelectionColor(color);
                }
            };

            // 既定値（透明）を起動時にも適用する（選択枠は色を選ぶまで見えない）
            ApplySelectionColor(System.Drawing.Color.Transparent);

            // 「既定に戻す」ボタンが選択中の色を書き戻せるようにする
            _selectionSelector = selector;
            return SampleSettings.Row("選択枠の色", selector);
        }

        // 選択枠の色を既定へ戻す（ColorSelector の値を変えると選択の通知で外観へ反映される）
        void ClearSelectionColor()
        {
            if (_selectionSelector is { } selector)
            {
                selector.SelectedColor = DefaultSelectionColor;
            }

            ApplySelectionColor(System.Drawing.Color.Transparent);
        }

        void AddFrame() => layer.AddFrame(new EsRect(120, 320, 300, 200));
        void AddBubble() => layer.AddBubble(new EsRect(300, 80, 320, 140), "新しい吹き出し");

        // 書式バーに出す項目を変える（作り直しと出し直しはパネルが行う。 表示中でも差し替えられる）
        void UpdateItems(Func<TextFormatBarItemVisibility, TextFormatBarItemVisibility> update)
        {
            editor.FormatBarItems = update(editor.FormatBarItems);
        }

        // 件数・選択・履歴の状態をまとめて出す（どの操作が効いたかを 1 行で確かめられる）
        void UpdateStatus() => _status.Text =
            $"{layer.Document.Items.Length} 件 / 選択: {ShortId(layer.Selected?.Id)}\n" +
            $"元に戻せる: {layer.CanUndo} / やり直せる: {layer.CanRedo}\n" +
            $"書式バー: {(editor.IsFormatBarOpen ? "表示" : "非表示")} / 外観パネル: {(editor.IsStylePanelOpen ? "表示" : "非表示")}\n" +
            $"選択の書式: 太字={layer.SelectedTextStyle.IsBold} 大きさ={layer.SelectedTextStyle.FontSize:0.#} " +
            $"枠線の太さ={layer.SelectedAppearance?.BorderThickness:0.#}";

        // 合成画像を書き出し、保存先を状態へ出す（選択枠・キャレットは描かない）
        void SaveComposed()
        {
            using var composed = layer.RenderComposedImage();
            var path = AnnotationJson.GetComposedPath(s_imagePath);
            composed.Save(path);
            _status.Text = $"合成画像: {path}";
        }

        // 位置が注釈に当たるかを状態へ出す（当たり判定の公開 API）
        void ShowHitTest() =>
            _status.Text = $"位置 (200, 200) は注釈に当たる: {layer.IsOverAnnotation(new EsPoint(200, 200))}";

        void SaveAnnotations()
        {
            // 0 件のときの後始末（付随ファイルの削除）はコアが単一所有する
            core.SaveOrRemoveCompanionFiles(s_imagePath, layer.Document, SaveComposed);
            _status.Text = layer.Document.Items.Length == 0
                ? "注釈が 0 件のため付随ファイルを削除しました。"
                : $"保存: {AnnotationJson.GetDocumentPath(s_imagePath)}";
        }

        void LoadAnnotations()
        {
            var path = AnnotationJson.GetDocumentPath(s_imagePath);
            if (!File.Exists(path))
            {
                _status.Text = $"注釈ファイルがありません: {path}";
                return;
            }

            layer.Document = core.Load(path);
            UpdateStatus();
        }
    }

    /// <summary>識別子を状態の表示用に短くする。</summary>
    /// <param name="id">識別子（未選択は null）。</param>
    /// <returns>先頭 8 文字（未選択は <c>なし</c>）。</returns>
    private static string ShortId(string? id) => id is null ? "なし" : id[..Math.Min(8, id.Length)];
}
