using System.Globalization;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.Annotation.Sample.Imaging;
using EsUtil.Ui.WinForms.SampleKit;
using Microsoft.Extensions.Logging;
using EsUtil.Feature.Annotation.Core.Defaults;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.StyledText;
using EsUtil.Feature.StyledText.Core.Defaults;
using EsUtil.Feature.StyledText.Presenter.Formatting;
using EsUtil.Platform.Core.Palette;

namespace EsUtil.Ui.WinForms.Annotation.Sample.Views;

/// <summary>注釈の動作確認フォーム。</summary>
/// <remarks>
/// <b>確認できること</b>: 枠線・吹き出しの追加と編集・選択とハンドル・しっぽの移動・本文のその場編集・文字単位の書式・元に戻す。<br/>
/// 画像は <see cref="TestImageFactory"/> が生成する（外部ファイルを必要としない）。<br/>
/// <b>配置</b>: サンプル共通の <see cref="SampleShell"/>（左: 設定 / 右上: 画像 / 右下: ログ）を使う。
/// </remarks>
internal static class MainForm
{
    /// <summary>注釈ファイルを書き出す元画像のパス（保存と読み込みで同じパスを使う）。</summary>
    private static readonly string s_imagePath =
        Path.Combine(Path.GetTempPath(), "esutil-annotation-sample.png");

    /// <summary>差し替え用の画像（押すたびに作ると解放されないため保持する）。</summary>
    private static EsReadOnlyBitmap? s_replacedImage;

    /// <summary>選択枠の色を選ぶボタン（「既定に戻す」で色を書き戻すために保持する）。</summary>
    private static Button? s_selectionButton;

    /// <summary>メイン フォームを生成する。</summary>
    /// <returns>生成したフォーム。</returns>
    public static Form Create()
    {
        // ── ログ（Serilog。 非同期に表示する） ──
        var logging = new SampleLogging();
        var logger = logging.Logger;
        logger.LogInformation("サンプルを起動しました。");

        var image = TestImageFactory.Create();
        var status = new Label { AutoSize = true, Text = "枠線か吹き出しをクリックして選択します。" };

        var editor = new AnnotationEditorPanel { Width = image.Width, Height = image.Height };
        var layer = editor.Layer;
        layer.Logger = logger;
        layer.LogPrefix = "[Annotation]";

        // 画像と文書を設定する（注釈の座標は元画像ピクセル）
        layer.Source = EsReadOnlyBitmap.FromBitmap(image);
        layer.SourcePixelWidth = image.Width;
        layer.SourcePixelHeight = image.Height;

        var core = layer.Core;
        var document = core.CreateDocument(image.Width, image.Height, "sample.png");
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
        var properties = Column(
            SampleSettings.Slider("表示倍率", 1.0, 0.5, 4.0, 0.25, true, ApplyZoom),
            SampleSettings.Slider("行間の倍率", AnnotationPresenter.LineHeightFactorDefault, 1.0, 2.0, 0.05, true,
                value => layer.LineHeightFactor = value),
            SampleSettings.Slider("選択枠の枠線の太さ", MarqueeAppearance.Default.BorderThickness, 1, 8, 1, true,
                value => layer.SelectionAppearance = layer.SelectionAppearance with { BorderThickness = value }),
            SampleSettings.Slider("ハンドルの大きさ", MarqueeOptions.Default.HandleSize, 6, 24, 2, true,
                value => layer.HandleSize = value),
            SampleSettings.Slider("ハンドルの枠線の太さ", MarqueeOptions.Default.HandleBorderThickness, 1, 6, 0.5, true,
                value => layer.HandleBorderThickness = value, scale: 10),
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
            SampleSettings.Check("画像を表示", true, value => layer.ShowImage = value));

        // ── API操作（対象コントロールのメソッド実行） ──
        var methods = Column(
            SampleSettings.Buttons(
                ("枠線を追加", () => layer.AddFrame(new EsRect(120, 320, 300, 200))),
                ("吹き出しを追加", () => layer.AddBubble(new EsRect(300, 80, 320, 140), "新しい吹き出し")),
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

                // **斜体・下線・取り消し線も入口を置く**: 文字単位の書式が本文へ描かれること（手動確認書 1）と、
                // 斜体でも行の高さが変わらないこと（同 4）を画面から確かめられるようにする
                ("選択の書式を斜体に", () => layer.TryApplyStyle(layer.SelectedTextStyle with { IsItalic = true })),
                ("選択の書式に下線", () => layer.TryApplyStyle(layer.SelectedTextStyle with { IsUnderline = true })),
                ("選択の書式に取り消し線", () => layer.TryApplyStyle(layer.SelectedTextStyle with { IsStrike = true })),
                ("選択の太字を切替", () => layer.TryTransformStyle(static style => style with { IsBold = !style.IsBold })),
                ("本文の 0〜5 を選択", () => layer.Select(0, 5))),
            SampleSettings.Buttons(
                // **既定値（12）と違う値にする**: 既定と同じ値を入れると画素が変わらず、余白だけが
                // 変わったことを画面から確かめられない（手動確認書 48）
                ("本文の余白を 24 に", () => layer.TrySetSelectedBodyPadding(24)),
                ("しっぽの幅を 30 に", () => layer.TryTransformSelectedTail(static tail => tail with { Width = 30 })),
                ("外観の枠線を 3 に", () => layer.TryTransformSelectedAppearance(static appearance => appearance with { BorderThickness = 3 }))),
            SampleSettings.Buttons(
                ("しっぽの辺を自動に", () => layer.TryTransformSelectedTail(static tail => tail with { BaseEdge = BubbleEdge.Auto })),
                ("しっぽの辺を下に", () => layer.TryTransformSelectedTail(static tail => tail with { BaseEdge = BubbleEdge.Bottom })),
                ("選択枠の色を既定に", ClearSelectionColor)),
            SampleSettings.Buttons(
                ("外観パネルを表示", () => layer.ShowStyleEditor()),
                ("外観パネルを閉じる", () => editor.CloseStylePanel()),
                ("切り取り", () => _ = editor.TryCutTextSelectionAsync())),
            SampleSettings.Buttons(
                ("貼り付け", () => editor.PasteText()),
                ("再描画を要求", () => layer.InvalidateRender()),
                ("合成画像を保存", () => SaveComposed())),
            SampleSettings.Buttons(
                ("当たり判定（位置 200,200）", () => ShowHitTest()),
                ("破棄済みの画像を設定", () => SetDisposedSource()),
                ("画像を差し替える（注釈を消す）", () => ReplaceImage())));

        // ── サンプル設定（サンプルアプリの外観と状態） ──
        var samples = Column(
            SampleSettings.LogLevel(logging),
            new Label { AutoSize = true, Text = "ダブルクリック: 本文の編集 / 右クリック: 外観と重なり順\n四隅と辺: サイズ変更 / しっぽの先端: 移動" },
            status,
            SampleSettings.Buttons(("テスト ログを出力（非同期）", () => logger.LogInformation("テスト ログ（非同期）"))));

        layer.SelectionChanged += (_, _) => UpdateStatus();
        layer.DocumentChanged += (_, _) => UpdateStatus();

        // プレビューへの操作の受け渡しはホストの仕事（サンプルは渡された操作と位置を状態へ出す）
        layer.PreviewGestureRequested += (_, e) =>
            status.Text = $"プレビューへ渡す: {e.Gesture} 位置=({e.X:0.#}, {e.Y:0.#}) 回数={e.ClickCount}";

        // 追加メニューの表示はホストの仕事（サンプルは要求された位置を状態とログへ出す）
        layer.AddMenuRequested += (_, e) =>
        {
            status.Text = $"追加メニュー: ({e.X:0.#}, {e.Y:0.#})";
            var text = string.Create(CultureInfo.InvariantCulture, $"追加メニュー: 位置=({e.X}, {e.Y})");
            logger.Log(LogLevel.Information, default, text, null, static (state, _) => state);
        };
        UpdateStatus();

        var content = new Panel { AutoScroll = true, Dock = DockStyle.Fill };
        content.Controls.Add(editor);

        var form = SampleShell.Create(
            "Annotation サンプル (WinForms)",
            properties,
            methods,
            samples,
            content,
            new SampleLogPanel(logging.Buffer));
        form.FormClosed += (_, _) =>
        {
            logging.Dispose();
            image.Dispose();
        };

        return form;

        // プレビューの表示倍率を変える（画像の表示矩形をレイヤーへ渡し、注釈を画像と一緒に拡大・縮小する）
        void ApplyZoom(double zoom)
        {
            editor.Width = (int)(image.Width * zoom);
            editor.Height = (int)(image.Height * zoom);
            layer.PreviewImageRect = new EsRect(0, 0, editor.Width, editor.Height);
        }

        // 破棄済みの画像を渡しても落ちないことを確かめる（描画は画像なしとして扱う）
        void SetDisposedSource()
        {
            var disposed = EsReadOnlyBitmap.Create(320, 240);
            disposed.Dispose();
            layer.Source = disposed;
            status.Text = "破棄済みの画像を設定しました。";
        }

        // 画像を差し替える（前の画像の注釈は残さない）
        void ReplaceImage()
        {
            s_replacedImage?.Dispose();
            s_replacedImage = EsReadOnlyBitmap.Create(image.Width / 2, image.Height / 2);
            layer.Source = s_replacedImage;
            layer.SourcePixelWidth = s_replacedImage.Width;
            layer.SourcePixelHeight = s_replacedImage.Height;
            layer.Document = core.CreateDocument(s_replacedImage.Width, s_replacedImage.Height, "replaced.png");
            status.Text = $"画像を差し替えました。 注釈={layer.Document.Items.Length} 件";
        }

        // 新規作成時の既定値を変える（既存の注釈は変わらない）
        void ApplyDraft(Func<AnnotationDraftDefaults, AnnotationDraftDefaults> update)
        {
            defaults = update(defaults);
            layer.DraftDefaults = defaults;
        }

        // 選択枠とハンドルの色を変える（注釈ごとの外観とは別。 ハンドルの塗りは白のまま）
        void ApplySelectionColor(Color color)
        {
            layer.SelectionAppearance = layer.SelectionAppearance with
            {
                BorderColor = color,
                HandleBorderColor = color,
            };
        }

        // 色を色ダイアログで選ぶ（WinForms には ColorSelector が無いため、色の入力は OS のダイアログを使う）
        Control SelectionColorRow()
        {
            var button = new Button
            {
                Width = SampleSettings.EditorWidth,
                Height = 24,
                FlatStyle = FlatStyle.Flat,
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(90, 90, 90);
            ShowSelectionColor(button, Color.Transparent);

            // 既定値（透明）を起動時にも適用する（選択枠は色を選ぶまで見えない）
            ApplySelectionColor(Color.Transparent);

            button.Click += (_, _) =>
            {
                // 透明のままでは色ダイアログの初期値にならないため、黒から選び始める
                var current = button.BackColor.A == 0 ? Color.Black : button.BackColor;
                using var dialog = new ColorDialog { Color = current, FullOpen = true };
                if (dialog.ShowDialog(button) != DialogResult.OK)
                {
                    return;
                }

                ShowSelectionColor(button, dialog.Color);
                ApplySelectionColor(dialog.Color);
            };

            // 「既定に戻す」ボタンが選択中の色を書き戻せるようにする
            s_selectionButton = button;
            return SampleSettings.Row("選択枠の色", button);
        }

        // 選択枠の色を既定（透明）へ戻す
        void ClearSelectionColor()
        {
            if (s_selectionButton is { } button)
            {
                ShowSelectionColor(button, Color.Transparent);
            }

            ApplySelectionColor(Color.Transparent);
        }

        // 色のボタンへ現在の色を出す（透明は色を塗れないため、表記で示す）
        static void ShowSelectionColor(Button button, Color color)
        {
            button.BackColor = color;
            button.Text = color.A == 0 ? "#00000000" : string.Empty;
            button.ForeColor = color.A == 0 ? Color.DimGray : SystemColors.ControlText;
        }

        // 書式バーに出す項目を変える（作り直しと出し直しはパネルが行う。 表示中でも差し替えられる）
        void UpdateItems(Func<TextFormatBarItemVisibility, TextFormatBarItemVisibility> update)
        {
            editor.FormatBarItems = update(editor.FormatBarItems);
        }

        // 件数・選択・履歴の状態をまとめて出す（どの操作が効いたかを 1 行で確かめられる）
        void UpdateStatus() => status.Text =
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
            status.Text = $"合成画像: {path}";
        }

        // 位置が注釈に当たるかを状態へ出す（当たり判定の公開 API）
        void ShowHitTest() =>
            status.Text = $"位置 (200, 200) は注釈に当たる: {layer.IsOverAnnotation(new EsPoint(200, 200))}";

        void SaveAnnotations()
        {
            // 0 件のときの後始末（付随ファイルの削除）はコアが単一所有する
            core.SaveOrRemoveCompanionFiles(s_imagePath, layer.Document, SaveComposed);
            status.Text = layer.Document.Items.Length == 0
                ? "注釈が 0 件のため付随ファイルを削除しました。"
                : $"保存: {AnnotationJson.GetDocumentPath(s_imagePath)}";
        }

        void LoadAnnotations()
        {
            var path = AnnotationJson.GetDocumentPath(s_imagePath);
            if (!File.Exists(path))
            {
                status.Text = $"注釈ファイルがありません: {path}";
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

    /// <summary>設定の行を縦に並べる。</summary>
    /// <param name="rows">行。</param>
    /// <returns>縦に並べた要素。</returns>
    private static Control Column(params Control[] rows)
    {
        var panel = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        panel.Controls.AddRange(rows);
        return panel;
    }
}
