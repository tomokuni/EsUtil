using Microsoft.Extensions.Logging;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Input;
using EsUtil.Platform.Core.Palette;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using EsUtil.Feature.Annotation.Presenter.Panel;
using EsUtil.Feature.Annotation.Logging;
using EsUtil.Feature.StyledText;
using EsUtil.Feature.StyledText.Presenter.Formatting;
using EsUtil.Ui.WinUI3.StyledText;
using EsUtil.Ui.WinUI3.ColorSelector;

namespace EsUtil.Ui.WinUI3.Annotation;

/// <summary>注釈の本文（表示とその場編集）と書式バーを 1 つにまとめたコントロール（WinUI 3 版）。</summary>
/// <remarks>
/// <b>セットで使う</b>: レイヤー（画像・注釈・入力）と書式バーを持つ。 2 つを別々に置くと、
/// 位置合わせと表示の切り替えをホストが書くことになる。<br/>
/// <b>位置と開閉はコアが決める</b>: <see cref="AnnotationPanelController"/> が「どこへ出すか・ドラッグで
/// どう動くか・いつ閉じるか」を単一所有する。 本クラスは <see cref="IAnnotationPanelHost"/> を実装し、
/// 重ねる先への追加・移動・削除だけを行う（4 つの UI 版で動作を揃えるため）。<br/>
/// <b>独立したウィンドウを作らない</b>: ウィンドウはタスク バーへ出る・アプリの後ろへ回る・フォーカスを
/// 奪うといった問題が版ごとに出るため、アプリの画面の最上位（<c>XamlRoot</c> の根）へ重ねる。<br/>
/// <b>全面を覆う要素を挟まない</b>: 挟むとパネルの外側の押下を吸ってしまい、注釈も書式バーも
/// 操作できなくなる。 位置は余白（<c>Margin</c>）で与える。
/// </remarks>
public sealed partial class AnnotationEditorPanel : Grid, IAnnotationPanelHost
{
    /// <summary>注釈の表示と編集を担うレイヤー。</summary>
    private readonly AnnotationLayerControl _layer;

    /// <summary>本文の書式を操作するバー。</summary>
    /// <summary>書式バー（編集中だけ表示する）。 独自の GUI へ差し替えられる。</summary>
    private IStyledTextFormatBar _formatBar;

    /// <summary>書式バーを作る処理（差し替えの入口）。</summary>
    private IStyledTextFormatBarFactory _formatBarFactory = new StyledTextFormatBarFactory();

    /// <summary>書式バーに出す項目の組み合わせ（保持する値）。</summary>
    private TextFormatBarItemVisibility _formatBarItems = TextFormatBarItemVisibility.Default;

    /// <summary>書式バーを出すコントローラー。</summary>
    private readonly AnnotationPanelController _formatBarPanel;

    /// <summary>右クリックの外観フライアウトを出すコントローラー。</summary>
    private readonly AnnotationPanelController _stylePanel;

    /// <summary>表示中のパネルの根（種別ごとに 1 つ。 使い回す）。</summary>
    private readonly Dictionary<AnnotationPanelKind, Border> _roots = [];

    /// <summary>表示中のパネルの左上（DIP）。</summary>
    private readonly Dictionary<AnnotationPanelKind, EsPoint> _positions = [];

    /// <summary>パネルを重ねた先（アプリの画面の最上位）。</summary>
    private Panel? _overlay;

    /// <summary>ドラッグ中のパネルの根（押下を受けた要素）。</summary>
    /// <summary>押したままのパネルの根（まだドラッグが始まっていない押下を含む）。</summary>
    private Border? _pressedRoot;

    /// <summary>ドラッグ中のパネルの根（<see cref="DragThreshold"/> を超えて動いた後）。</summary>
    private Border? _draggingRoot;

    /// <summary>押した位置（重ねた先の座標の DIP）。 ドラッグの開始の判定に使う。</summary>
    private EsPoint _pressPosition;

    /// <summary>外観パネルを開いた押下で「外側を押したら閉じる」判定を飛ばすかどうか。</summary>
    private bool _swallowNextOutsidePress;

    /// <summary>外側の押下を監視している根（二重に繋がないための目印）。</summary>
    private Panel? _hookedRoot;

    /// <summary>本文の表示を担うコントロール（選択中の吹き出しの本文の上へ重ねる）。</summary>
    private readonly StyledText.StyledTextControl _textEditor;

    /// <summary>本文コントロールへ写した吹き出しの識別子（変化の検出に使う）。</summary>
    private string? _syncedTextId;

    /// <summary>注釈の本文編集と書式バーをまとめたコントロールを初期化する。</summary>
    public AnnotationEditorPanel()
    {
        _layer = new AnnotationLayerControl();
        FormatBarOptions = new()
        {
            CreateColorInput = (color, textFormat) => AnnotationEditorControls.CreateSelector(
                color, textFormat, _configureColorSelector),
        };

        _formatBarPanel = new AnnotationPanelController(this, AnnotationPanelAppearance.FormatBar, () => _layer.Logger);
        _stylePanel = new AnnotationPanelController(this, AnnotationPanelAppearance.StyleEditor, () => _layer.Logger);

        // **本文の表示は専用のコントロールが担う**: 選択中の吹き出しの本文の上へ重ね、本文の文字・
        // 選択範囲・キャレット・変換中の文字列を描く（レイヤーは本文を描かない）。
        // 入力とフォーカスはレイヤーが持つため、本コントロールは表示専用にする。
        // **配置は親が与える**: 幅・高さを自分で持たず（<c>Stretch</c> のまま）、
        // <see cref="ArrangeOverride"/> が本文の矩形を <c>Arrange</c> で与える
        // （自分で大きさを持つと、配置の途中で書き換えることになりレイアウトが収束しない。実測）。
        _textEditor = new StyledText.StyledTextControl
        {
            IsInputEnabled = false,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed,
            IsTabStop = true,
            MeasureText = StyledText.RichTextPainter.Measure,
            Editor = _layer.Session.Editor,
        };

        Children.Add(_layer);
        Children.Add(_textEditor);

        // **書式バーは本文コントロールの後に作る**: バーは本文へのフォーカスとキー転送を受け取る
        _formatBar = CreateFormatBar();

        _layer.EditingChanged += (_, _) =>
        {
            if (_layer.IsEditing)
            {
                // **バーは選択ができてから出す**: 編集中でも 1 文字以上を選ぶまでは出さない
                UpdateFormatBarVisibility();

                // **入力と IME は本文コントロールが持つ**: 編集を始めたらコントロールへフォーカスを移す
                if (DispatcherQueue is { } queue)
                {
                    queue.TryEnqueue(() =>
                    {
                        if (_layer.IsEditing)
                        {
                            _textEditor.Focus(FocusState.Programmatic);
                        }
                    });
                }

                return;
            }

            _formatBarPanel.Close();
        };

        _layer.TextSelectionChanged += (_, _) => UpdateFormatBarVisibility();

        _layer.SelectionChanged += (_, _) =>
        {
            UpdateFormatBarVisibility();

            // 外観パネルは「選んでいる注釈」を編集するため、選択が変わったら閉じる
            if (!_layer.IsEditing)
            {
                _stylePanel.Close();
            }
        };

        _layer.StyleEditorRequested += (_, e) => ShowStylePanel(e.X, e.Y, e.IsFromPointer);

        // **選択の変更は 2 か所へ伝える**: 書式バーの表示と、レイヤーの購読者（ホスト）への通知。
        _textEditor.SelectionChanged += (_, _) =>
        {
            _layer.NotifyTextSelectionChanged();
            UpdateFormatBarVisibility();
        };

        // 文書・選択・編集の状態が変わったら、重ねた本文コントロールの内容と位置を追随させる
        _layer.DocumentChanged += (_, _) => SyncTextEditor();
        _layer.SelectionChanged += (_, _) => SyncTextEditor();
        _layer.EditingChanged += (_, _) => SyncTextEditor();

        // 選択範囲の変更は本文コントロールが描くため、変わったら渡し直す
        _layer.TextSelectionChanged += (_, _) => SyncTextEditor();

        // **確定した本文はセッション（文書）へ書き戻す**: 書き戻しの経路を 1 本にする
        _textEditor.RichTextChanged += (_, _) => OnTextEditorChanged();
        _textEditor.EditingChanged += (_, _) =>
        {
            if (_layer.IsEditing && !_textEditor.IsEditing)
            {
                _layer.Session.EndEdit();
            }
        };

    }

    /// <summary>選択中の本文をクリップボードへコピーする。</summary>
    /// <remarks>
    /// <b>クリップボードの処理は本文コントロールが単一所有する</b>: 注釈のレイヤーは持ちません
    /// （キーと API の両方から同じ処理を呼べるよう、入口だけをここに置きます）。
    /// </remarks>
    public void CopyTextSelection()
    {
        _layer.Logger.LogTextOperation(
            "コピー", _textEditor.CaretIndex, _textEditor.SelectionStart, _textEditor.SelectionLength, _textEditor.GetSelectedText());
        _ = _textEditor.CopyAsync();
    }

    /// <summary>選択中の本文をクリップボードへ切り取る。</summary>
    public void CutTextSelection()
    {
        _layer.Logger.LogTextOperation(
            "切り取り", _textEditor.CaretIndex, _textEditor.SelectionStart, _textEditor.SelectionLength, _textEditor.GetSelectedText());
        _ = _textEditor.CutAsync();
    }

    /// <summary>クリップボードの文字列をキャレットの位置へ貼り付ける。</summary>
    public void PasteText() => _ = PasteAndLogAsync();

    /// <summary>クリップボードの文字列を貼り付け、操作の内容と値を記録する。</summary>
    /// <returns>貼り付けの非同期処理。</returns>
    private async Task PasteAndLogAsync()
    {
        var inserted = await _textEditor.PasteAsync();
        if (inserted is null)
        {
            return;
        }

        _layer.Logger.LogTextOperation(
            "貼り付け", _textEditor.CaretIndex, _textEditor.SelectionStart, _textEditor.SelectionLength, inserted);
    }
    /// <summary>注釈の表示と編集を担うレイヤーを取得する。</summary>
    public AnnotationLayerControl Layer => _layer;

    /// <summary>ログの出力先を取得または設定する（レイヤーへ委譲する）。</summary>
    /// <value>ロガー。 null を設定すると出力しない。</value>
    public ILogger Logger
    {
        get => _layer.Logger;
        set => _layer.Logger = value;
    }

    /// <summary>ログの接頭辞を取得または設定する（レイヤーへ委譲する）。</summary>
    /// <value>接頭辞（例: <c>[Annotation]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    public string? LogPrefix
    {
        get => _layer.LogPrefix;
        set => _layer.LogPrefix = value;
    }
    /// <summary>本文を編集中かどうかを取得する。</summary>
    /// <value>編集中の場合は <see langword="true"/>。 書式バーは 1 文字以上を選んでいる間だけ出る。</value>
    public bool IsEditing => _layer.IsEditing;

    /// <summary>編集中に書式バーを自動で表示するかどうかを取得または設定する。</summary>
    /// <value>自動で表示する場合は <see langword="true"/>（既定）。 ホストが独自にバーを出す場合は <see langword="false"/>。</value>
    /// <remarks>
    /// <b>表示の条件は本文コントロールが単一所有する</b>: 編集中であること・自動表示が有効であること・
    /// 1 文字以上を選んでいることの 3 つを満たす間だけ表示する（<c>StyledTextControl.ShouldShowFormatBar</c>）。
    /// </remarks>
    public bool ShowFormatBarWhileEditing
    {
        get => _textEditor.ShowFormatBarWhileEditing;
        set
        {
            var previous = _textEditor.ShowFormatBarWhileEditing;
            if (previous != value)
            {
                _textEditor.ShowFormatBarWhileEditing = value;
                _layer.Logger.LogSettingChanged(nameof(ShowFormatBarWhileEditing), previous, value);
            }

            UpdateFormatBarVisibility();
        }
    }

    /// <summary>書式バーの色の入力欄へ出す表記を取得または設定する。</summary>
    /// <remarks>
    /// <b>値は注釈レイヤーが単一所有する</b>: 右クリックの外観フライアウトと同じ値を使う
    /// （書式バーとフライアウトで色の見え方が食い違わない）。 バーを作り直しても値は失われない。
    /// </remarks>
    public ColorTextFormat ColorTextFormat
    {
        get => _layer.ColorTextFormat;
        set
        {
            if (_layer.ColorTextFormat == value)
            {
                return;
            }

            _layer.Logger.LogSettingChanged(
                nameof(ColorTextFormat), _layer.ColorTextFormat.ToString(), value.ToString());
            _layer.ColorTextFormat = value;
            _formatBar.TextFormat = value;
        }
    }

    /// <summary>パネルを置ける領域（DIP）を取得する。</summary>
    /// <value>注釈レイヤーが占める範囲を外側へ広げ、ウィンドウの内側との交わりを取ったもの（重ねた先の座標）。</value>
    /// <remarks>
    /// <b>ウィンドウの内側へ収める</b>: パネルはウィンドウの内側へ切れて見えなくなるため、レイヤーの
    /// 範囲へ挟まず、外側へ広げた範囲とウィンドウの内側との交わりを使う（規則は
    /// <see cref="AnnotationPanelPlacement.ResolveAvailableArea"/> が単一所有する）。<br/>
    /// <b>実寸が取れないときはレイヤーの範囲</b>: レイアウト前は <c>ActualWidth</c> が 0 のため、
    /// その場合はレイヤーの範囲をそのまま使う。
    /// </remarks>
    public EsRect AvailableArea
    {
        get
        {
            var width = _layer.ActualWidth > 0 ? _layer.ActualWidth : ActualWidth;
            var height = _layer.ActualHeight > 0 ? _layer.ActualHeight : ActualHeight;
            if (width <= 0 || height <= 0)
            {
                return default;
            }

            var origin = ToOverlayPoint(default);
            return Round(AnnotationPanelPlacement.ResolveAvailableArea(
                new EsRect(origin.X, origin.Y, width, height),
                VisibleBounds(),
                AnnotationPanelMetrics.OutsideAllowance));
        }
    }

    /// <summary>単精度の変換で生じた誤差を落とす。</summary>
    /// <param name="rect">変換した矩形。</param>
    /// <returns>1/100 DIP へ丸めた矩形。</returns>
    private static EsRect Round(EsRect rect)
        => new(Math.Round(rect.X, 2), Math.Round(rect.Y, 2), Math.Round(rect.Width, 2), Math.Round(rect.Height, 2));

    /// <summary>アプリのウィンドウの内側（重ねた先の座標）を取得する。</summary>
    /// <returns>見えている範囲。 取得できない場合は既定値。</returns>
    private EsRect VisibleBounds()
        => XamlRoot?.Content is Panel root && root.ActualWidth > 0 && root.ActualHeight > 0
            ? new EsRect(0, 0, root.ActualWidth, root.ActualHeight)
            : default;

    /// <summary>表示中のパネルの左上（DIP）を取得する。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <returns>左上の位置。 表示していない場合は原点。</returns>
    public EsPoint GetPanelPosition(AnnotationPanelKind kind)
        => _positions.TryGetValue(kind, out var position) ? position : default;

    /// <summary>表示中のパネルの大きさ（DIP）を取得する。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <returns>パネルの大きさ。 表示していない場合は原点。</returns>
    public EsSize GetPanelSize(AnnotationPanelKind kind) => MeasurePanel(kind);

    /// <summary>パネルを作って表示する。</summary>
    /// <param name="kind">パネルの種別（中身を決める）。</param>
    /// <param name="appearance">外観（枠・余白・幅）。</param>
    /// <param name="position">左上の位置（アプリの画面の左上を原点とする DIP）。</param>
    public void CreatePanel(
        AnnotationPanelKind kind, AnnotationPanelAppearance appearance, EsPoint position)
    {
        RemovePanel(kind);

        if (ResolveOverlay() is not { } overlay)
        {
            return;
        }

        // 根は種別ごとに 1 度だけ作って使い回す（中身を作り直すと購読が増える）
        if (!_roots.TryGetValue(kind, out var root))
        {
            root = new Border
            {
                Child = kind == AnnotationPanelKind.FormatBar
                    ? _formatBar.View
                    : new AnnotationStylePanel(_layer, _configureColorSelector),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };

            _roots[kind] = root;
        }

        // **中身は表示のたびに作り直す**: 吹き出しの設定は「吹き出しを選んでいるとき」だけ出す。
        // 一度作った中身を使い回すと、最初に枠線を右クリックした後は吹き出しの設定が出ない。
        // **書式バーも付け直す**: バーは `FormatBarItems` / `FormatBarFactory` で作り直されるため、
        // 根を使い回したまま中身を差し替えないと、古いバーが出続ける。
        if (kind != AnnotationPanelKind.FormatBar)
        {
            root.Child = new AnnotationStylePanel(_layer, _configureColorSelector);
        }
        else
        {
            root.Child = _formatBar.View;

            // 高さはコアの固定値で確定する（見積りと実寸のずれで注釈に重なるのを防ぐ）
            root.Height = appearance.ResolvePanelHeight(appearance.FixedContentHeight);

            // **バーはフォーカスを取らない**: 中のボタンがフォーカスを取ると本文からキーボード
            // フォーカスが外れ、以降のキー入力が本文へ届かない（実測）。 中身は押下で操作する。
            // 実体化の前は走査しても何も無いため、最初のレイアウトが済んだ時点で 1 度だけ整える。
            void PrepareForPointerOperation(object? sender, object args)
            {
                _ = sender;
                _ = args;
                root.LayoutUpdated -= PrepareForPointerOperation;
                DisableFocusOnInteraction(root);
            }

            root.LayoutUpdated += PrepareForPointerOperation;
        }

        root.Background = StyledText.RichTextPainter.ToBrush(appearance.Background);
        root.BorderBrush = StyledText.RichTextPainter.ToBrush(appearance.Border);
        root.BorderThickness = new Thickness(appearance.BorderThickness);
        root.CornerRadius = new CornerRadius(appearance.CornerRadius);
        root.Padding = new Thickness(
            appearance.Padding, appearance.VerticalPadding,
            appearance.Padding, appearance.VerticalPadding);

        // **処理済みの押下も受ける**: 中身（ボタン・入力欄）は押下を処理済みにするため、通常の購読では
        // 届かない。 バーの全域を掴めるようにするため、処理済みも受ける
        root.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, e) => BeginPanelDrag(kind, root, e)), handledEventsToo: true);
        root.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler((_, e) => ContinuePanelDrag(kind, root, e)), handledEventsToo: true);
        root.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, e) => EndPanelDrag(kind, root, e)), handledEventsToo: true);

        // **ウィンドウの中へ重ねる**: ポップアップ（別のウィンドウ）に載せると、開いた時点と
        // 押した時点でアプリのウィンドウが非アクティブになり、本文からキーボード フォーカスが
        // 外れる（以降のキー入力が本文へ届かない。実測）。
        if (!ReferenceEquals(root.Parent, overlay))
        {
            if (root.Parent is Panel previous)
            {
                previous.Children.Remove(root);
            }

            overlay.Children.Add(root);
            SpanAllCells(root, overlay);
        }

        ApplyPosition(kind, position);

        // **実寸を確定させる**: レイアウト前の測定は高さを正しく返さない。
        // ここでレイアウトを走らせると、ホストが実寸を報告でき、コアが位置を決め直せる。
        root.UpdateLayout();

        // **実寸が決まってから収め直す**: 出した直後の `ActualWidth` は 0 のため、最初の収め方では
        // 画面の外へはみ出します。
        if (DispatcherQueue is { } queue)
        {
            queue.TryEnqueue(() => ApplyPosition(kind, position));
        }
    }

    /// <summary>パネルを移動する。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <param name="position">左上の位置（アプリの画面の左上を原点とする DIP）。</param>
    public void MovePanel(AnnotationPanelKind kind, EsPoint position)
    {
        if (_roots.ContainsKey(kind))
        {
            ApplyPosition(kind, position);
        }
    }

    /// <summary>パネルを画面から外す（根と中身は残す）。</summary>
    /// <param name="kind">パネルの種別。</param>
    public void DestroyPanel(AnnotationPanelKind kind) => RemovePanel(kind);

    /// <summary>右クリック位置へ外観の編集パネルを表示する。</summary>
    /// <param name="x">位置（このコントロールの座標）。</param>
    /// <param name="y">位置（このコントロールの座標）。</param>
    /// <remarks>
    /// <b>位置と寿命はコアが決める</b>: 置ける領域（キャプチャ ページ）の内側へ収め、右クリックした位置へ出し、
    /// 外側をクリックすると閉じる。 余白を押したまま動かすと移動する。
    /// </remarks>
    /// <remarks>
    /// <b>位置はコアが決める</b>: 右クリックした位置へ出し、置ける領域の内側へ収める
    /// （<see cref="AnnotationPanelController.Constrain"/>）。 レイアウト前の測定ではなく、レイアウト後の
    /// 実寸で収める（<see cref="CreatePanel"/> がレイアウトを確定させる）。
    /// </remarks>
    public void ShowStylePanel(double x, double y) => ShowStylePanel(x, y, isFromPointer: false);

    /// <summary>右クリック位置へ外観の編集パネルを表示する。</summary>
    /// <param name="x">位置（このコントロールの座標）。</param>
    /// <param name="y">位置（このコントロールの座標）。</param>
    /// <param name="isFromPointer">ポインターの押下から出した要求かどうか（その押下では閉じない）。</param>
    private void ShowStylePanel(double x, double y, bool isFromPointer)
    {
        // **開いた押下では閉じない**: この押下は根の「外側を押したら閉じる」判定にも届くため、
        // 1 回だけ判定を飛ばす（飛ばさないとパネルが開いた直後に閉じる）。
        _swallowNextOutsidePress = isFromPointer;

        _stylePanel.Show(
            AnnotationPanelKind.StyleEditor, ToOverlayPoint(new Windows.Foundation.Point(x, y)));
        _stylePanel.Constrain(MeasurePanel(AnnotationPanelKind.StyleEditor));
    }

    /// <summary>書式バーを表示中かどうかを取得する。</summary>
    /// <value>編集中で 1 文字以上を選んでいる間は <see langword="true"/>。</value>
    public bool IsFormatBarOpen => _formatBarPanel.IsOpen;

    /// <summary>外観の編集パネルが出ているかどうかを取得する。</summary>
    public bool IsStylePanelOpen => _stylePanel.IsOpen;

    /// <summary>外観の編集パネルを閉じる。</summary>
    public void CloseStylePanel() => _stylePanel.Close();

    /// <summary>現在の編集状態に合わせて書式バーを出すか閉じるかを決める。</summary>
    /// <remarks>
    /// <b>条件は本文コントロールが持つ</b>: 編集中で、自動表示が有効で、1 文字以上を選んでいる間だけ出す。
    /// 選択が無い（適用先が決まらない）間は出さない。 位置は <see cref="ShowFormatBar"/> が決める。
    /// </remarks>
    private void UpdateFormatBarVisibility()
    {
        if (!_textEditor.ShouldShowFormatBar)
        {
            _formatBarPanel.Close();
            return;
        }

        _formatBar.RefreshState();
        ShowFormatBar();
    }

    /// <summary>書式バーを本文の外（本文に被さらない位置）へ出し直す。</summary>
    /// <remarks>
    /// <b>本文に被せない</b>: 編集中の文字が隠れて読めない。 位置の判断は
    /// 提示層（<see cref="AnnotationPanelPlacement.ResolveOutside"/>）が単一所有する。<br/>
    /// <b>実寸で置き直す</b>: レイアウト前の測定は高さを正しく返さないことがあるため、一度置いて
    /// レイアウトを確定させてからコアに実寸で決め直させる。
    /// </remarks>
    private void ShowFormatBar()
    {
        var body = ToOverlayRect(_layer.GetSelectedBoundsRect());

        // **表示中は位置だけ移す**: 表示し直すとパネルの再作成が挟まり、選択のたびに書式バーがちらつく。
        if (_formatBarPanel.IsOpen)
        {
            _formatBarPanel.RepositionOutside(body, AnnotationPanelMetrics.FormatBarGap);
            return;
        }

        _formatBarPanel.ShowOutside(
            AnnotationPanelKind.FormatBar, body, MeasureFormatBar(), AnnotationPanelMetrics.FormatBarGap);
        _formatBarPanel.RepositionOutside(body, AnnotationPanelMetrics.FormatBarGap);
    }

    /// <summary>書式バーの大きさ（DIP）を測る。</summary>
    /// <returns>実寸。 測れない場合は希望寸法。</returns>
    /// <remarks>
    /// <b>置ける幅を上限にして測る</b>: 幅を無限にして測ると中身（フォント名・色）が伸びきった寸法が返り、
    /// その寸法で位置を決めると置ける領域の外へ出る。
    /// </remarks>
    private EsSize MeasureFormatBar()
    {
        var measured = MeasurePanel(AnnotationPanelKind.FormatBar);
        if (measured.Width > 0 && measured.Height > 0)
        {
            return measured;
        }

        var area = AvailableArea;
        var widthLimit = area.Width > 0 ? area.Width : double.PositiveInfinity;
        _formatBar.View.Measure(new Windows.Foundation.Size(widthLimit, double.PositiveInfinity));
        var size = _formatBar.View.DesiredSize;
        return AnnotationPanelAppearance.FormatBar.ResolvePanelSize(new EsSize(size.Width, size.Height));
    }

    /// <summary>パネルの大きさ（DIP）を測る。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <returns>実寸。 まだ置いていない場合は希望寸法。</returns>
    /// <remarks>
    /// <b>根ではなく中身を測る</b>: 根はレイアウトのたびに引き伸ばされることがあり、実寸が画面の
    /// 大きさになる。
    /// </remarks>
    private EsSize MeasurePanel(AnnotationPanelKind kind)
    {
        if (!_roots.TryGetValue(kind, out var root))
        {
            return default;
        }

        if (root.Child is FrameworkElement content)
        {
            content.Measure(new Windows.Foundation.Size(
                double.PositiveInfinity, double.PositiveInfinity));
            var desired = content.DesiredSize;
            var appearance = KindAppearance(kind);
            return new EsSize(
                desired.Width + (appearance.Padding * 2) + (appearance.BorderThickness * 2),
                appearance.ResolvePanelHeight(desired.Height));
        }

        return new EsSize(root.ActualWidth, root.ActualHeight);
    }

    /// <summary>種別の外観を取得する（パネルはどちらか 1 つしか持たない）。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <returns>外観。</returns>
    private static AnnotationPanelAppearance KindAppearance(AnnotationPanelKind kind)
        => kind == AnnotationPanelKind.FormatBar
            ? AnnotationPanelAppearance.FormatBar
            : AnnotationPanelAppearance.StyleEditor;

    /// <summary>種別のパネルを画面から外す（根と中身は残す）。</summary>
    /// <param name="kind">パネルの種別。</param>
    private void RemovePanel(AnnotationPanelKind kind)
    {
        if (_roots.TryGetValue(kind, out var root) && root.Parent is Panel parent)
        {
            parent.Children.Remove(root);
        }
    }

    /// <summary>パネルの位置を重ねる先へ適用する。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <param name="position">左上の位置（DIP）。</param>
    /// <remarks>
    /// <b>余白（<c>Margin</c>）で位置を与える</b>: 重ねる先はアプリの画面の最上位であり、
    /// 位置はその座標で与える。 ウィンドウの外へは出せないが、代わりにアプリのウィンドウが
    /// 非アクティブにならない（本文のキーボード フォーカスが保たれる）。
    /// </remarks>
    private void ApplyPosition(AnnotationPanelKind kind, EsPoint position)
    {
        _positions[kind] = position;

        if (!_roots.TryGetValue(kind, out var root) || root.Parent is not Panel parent)
        {
            return;
        }

        // **重ねる先の内側へ収める**: 収める規則は提示層の AnnotationPanelPlacement.Clamp が
        // 単一所有する。 **実寸が取れないときは中身を測る**（出した直後の ActualWidth は 0）。
        var measured = GetPanelSize(kind);
        var width = root.ActualWidth > 0 ? root.ActualWidth : measured.Width;
        var height = root.ActualHeight > 0 ? root.ActualHeight : measured.Height;
        var available = new EsRect(0, 0, parent.ActualWidth, parent.ActualHeight);
        var clamped = AnnotationPanelPlacement.Clamp(position, width, height, available);
        root.Margin = new Thickness(clamped.X, clamped.Y, 0, 0);
        _positions[kind] = clamped;
    }

    /// <summary>要素とその子孫をフォーカス不可にする。</summary>
    /// <param name="element">対象の要素。</param>
    /// <remarks>
    /// <b>本文のキーボード フォーカスを保つ</b>: バーの中のボタンがフォーカスを取ると、以降の
    /// キー入力が本文へ届かない（実測）。 バーは押下だけで操作する。
    /// </remarks>
    private static void DisableFocusOnInteraction(DependencyObject element)
    {
        if (element is Control control)
        {
            control.IsTabStop = false;
            control.AllowFocusOnInteraction = false;
        }

        var count = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            DisableFocusOnInteraction(Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(element, i));
        }
    }

    /// <summary>重ねる先が格子のとき、要素を全セルにまたがらせる。</summary>    /// <param name="element">重ねる要素。</param>
    /// <param name="parent">重ねる先。</param>
    /// <remarks>
    /// <b>1 つのセルに置かない</b>: アプリの根が格子（設定欄とキャンバスの 2 列など）のとき、
    /// 1 つのセルへ置くとそのセルの内側だけに切られて見えなくなる（実測）。
    /// </remarks>
    private static void SpanAllCells(FrameworkElement element, Panel parent)
    {
        if (parent is not Grid grid)
        {
            return;
        }

        Grid.SetColumn(element, 0);
        Grid.SetRow(element, 0);
        Grid.SetColumnSpan(element, Math.Max(1, grid.ColumnDefinitions.Count));
        Grid.SetRowSpan(element, Math.Max(1, grid.RowDefinitions.Count));
    }

    /// <summary>パネルを重ねる先（アプリの画面の最上位）を取得する。</summary>
    /// <returns>重ねる先。 取得できない場合は <see langword="null"/>。</returns>
    /// <remarks>
    /// <b>根の <c>Panel</c> へ直接足す</b>: 全面を覆う <c>Canvas</c> を挟むと、パネルの外側の押下を
    /// 吸ってしまい注釈も書式バーも操作できなくなる。 位置は余白で与える。
    /// </remarks>
    private Panel? ResolveOverlay()
    {
        if (_overlay is { } existing && existing.XamlRoot is not null)
        {
            return existing;
        }

        if (XamlRoot?.Content is not Panel rootPanel)
        {
            return null;
        }

        _overlay = rootPanel;

        // パネルの外側の押下で外観フライアウトを閉じる（根で拾う。 子は自分の分だけ処理する）。
        // 根は作り直されうるため、同じ根へ二重に繋がないよう目印を持つ
        if (!ReferenceEquals(_hookedRoot, rootPanel))
        {
            _hookedRoot = rootPanel;
            rootPanel.AddHandler(
                UIElement.PointerPressedEvent,
                new PointerEventHandler(OnRootPointerPressed),
                handledEventsToo: true);
        }

        return rootPanel;
    }

    /// <summary>根で押下を受けたときに、パネルの外側なら外観フライアウトを閉じる。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">押下の引数。</param>
    private void OnRootPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_swallowNextOutsidePress)
        {
            _swallowNextOutsidePress = false;
            return;
        }

        if (_overlay is not { } overlay)
        {
            return;
        }

        _ = sender;
        var position = e.GetCurrentPoint(overlay).Position;
        _stylePanel.CloseIfOutside(new EsPoint(position.X, position.Y));
    }

    /// <summary>このコントロールの座標（DIP）を重ねた先の座標（DIP）へ変換する。</summary>
    /// <param name="point">このコントロールの座標。</param>
    /// <returns>重ねた先の座標。 取得できない場合はそのまま返す。</returns>
    /// <remarks>
    /// <b>1/100 DIP までに丸める</b>: WinUI 3 の <c>Point</c> は単精度であり、変換すると
    /// <c>761.599975585938</c> のような誤差を含む。 そのままではログ・パネルの位置へ誤差が広がる。
    /// </remarks>
    private EsPoint ToOverlayPoint(Windows.Foundation.Point point)
    {
        // 置ける領域はパネルを置く前に問い合わせられるため、重ねる先は都度解決する
        if (_overlay is null)
        {
            _ = ResolveOverlay();
        }

        if (_overlay is not { } overlay)
        {
            return Round(new EsPoint(point.X, point.Y));
        }

        try
        {
            var local = TransformToVisual(overlay).TransformPoint(point);
            return Round(new EsPoint(local.X, local.Y));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            // ツリーへ繋がっていない間は変換できない。 位置はそのまま使う（見えないより出すほうがよい）
            return Round(new EsPoint(point.X, point.Y));
        }
    }

    /// <summary>単精度の変換で生じた誤差を落とす。</summary>
    /// <param name="point">変換した座標。</param>
    /// <returns>1/100 DIP へ丸めた座標。</returns>
    private static EsPoint Round(EsPoint point)
        => new(Math.Round(point.X, 2), Math.Round(point.Y, 2));

    /// <summary>このコントロールの矩形（DIP）を重ねた先の座標（DIP）へ変換する。</summary>
    /// <param name="rect">このコントロールの矩形。</param>
    /// <returns>重ねた先の矩形。</returns>
    private EsRect ToOverlayRect(EsRect rect)
    {
        var origin = ToOverlayPoint(new Windows.Foundation.Point(rect.X, rect.Y));
        return new EsRect(origin.X, origin.Y, rect.Width, rect.Height);
    }

    /// <summary>パネルを押した（まだドラッグは始めない）。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <param name="root">パネルの根。</param>
    /// <param name="e">押下の引数。</param>
    /// <remarks>
    /// <b>押下では動かさない</b>: 押しただけで動かすと、ボタンの操作ができなくなる。 押した位置を覚えるだけで、
    /// <b>動きが <see cref="DragThreshold"/> を超えた時点</b>で初めて動かす（<see cref="ContinuePanelDrag"/>）。<br/>
    /// <b>外観のパネルは余白だけ</b>: 中身にはスライダーがあり、ドラッグが値の変更と競合する。
    /// </remarks>
    private void BeginPanelDrag(AnnotationPanelKind kind, Border root, PointerRoutedEventArgs e)
    {
        if (_overlay is not { } overlay
            || (kind != AnnotationPanelKind.FormatBar && IsInteractiveSource(e.OriginalSource, root))
            || !e.GetCurrentPoint(root).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // **項目の押下は妨げない**: ここでは処理済みにせず、捕捉もしない（ドラッグが始まるまで項目が使える）
        _pressedRoot = root;
        _draggingRoot = null;
        var position = e.GetCurrentPoint(overlay).Position;
        _pressPosition = new EsPoint(position.X, position.Y);
    }

    /// <summary>押下の発生元が操作可能な要素かどうかを判定する（パネルのドラッグ可否）。</summary>
    /// <param name="source">押下の発生元。</param>
    /// <param name="root">パネルの根。</param>
    /// <returns>操作可能な要素（タブ移動の対象になる要素）から始まった場合は <see langword="true"/>。</returns>
    private static bool IsInteractiveSource(object? source, Border root)
    {
        for (var current = source as DependencyObject;
            current is not null && !ReferenceEquals(current, root);
            current = VisualTreeHelper.GetParent(current))
        {
            if (current is Control { IsTabStop: true })
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>パネルをドラッグして動かす。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <param name="root">パネルの根。</param>
    /// <param name="e">ポインターの引数。</param>
    private void ContinuePanelDrag(
        AnnotationPanelKind kind, Border root, PointerRoutedEventArgs e)
    {
        if (!ReferenceEquals(_pressedRoot, root) || _overlay is not { } overlay)
        {
            return;
        }

        // ボタンを離した後の通知が来たら押下を終える（パネルの外で離した場合に押したままにならない）
        if (!e.GetCurrentPoint(root).Properties.IsLeftButtonPressed)
        {
            EndPress(kind);
            return;
        }

        var current = e.GetCurrentPoint(overlay).Position;
        var position = new EsPoint(current.X, current.Y);
        if (_draggingRoot is null)
        {
            if (!DragThreshold.IsExceeded(_pressPosition, position))
            {
                return;
            }

            // **ドラッグが始まったら押下を項目から取り上げる**: 取り上げると項目は「押された」状態を
            // 失うため、離してもクリックにならない（ドラッグをボタンの操作と見なさない）
            _draggingRoot = root;
            Controller(kind).BeginDrag(_pressPosition);
            root.CapturePointer(e.Pointer);
        }

        Controller(kind).DragTo(position);
        e.Handled = true;
    }

    /// <summary>パネルのドラッグを終える。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <param name="root">パネルの根。</param>
    /// <param name="e">ポインターの引数。</param>
    private void EndPanelDrag(
        AnnotationPanelKind kind, Border root, PointerRoutedEventArgs e)
    {
        if (_pressedRoot is null)
        {
            return;
        }

        var wasDragging = _draggingRoot is not null;
        EndPress(kind);
        root.ReleasePointerCapture(e.Pointer);

        if (wasDragging)
        {
            e.Handled = true;
        }
    }

    /// <summary>押下の状態を終える（ドラッグも終える）。</summary>
    /// <param name="kind">パネルの種別。</param>
    private void EndPress(AnnotationPanelKind kind)
    {
        if (_draggingRoot is not null)
        {
            Controller(kind).EndDrag();
        }

        _pressedRoot = null;
        _draggingRoot = null;
    }

    /// <summary>種別ごとのコントローラーを取得する。</summary>
    /// <param name="kind">パネルの種別。</param>
    /// <returns>コントローラー。</returns>
    private AnnotationPanelController Controller(AnnotationPanelKind kind)
        => kind == AnnotationPanelKind.FormatBar ? _formatBarPanel : _stylePanel;

    /// <summary>子要素の寸法を測る（レイヤーは全面、本文コントロールは本文の矩形）。</summary>
    /// <param name="availableSize">使える領域。</param>
    /// <returns>必要な寸法（レイヤーの希望寸法）。</returns>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        _layer.Measure(availableSize);
        _textEditor.Measure(availableSize);
        return _layer.DesiredSize;
    }

    /// <summary>子要素を配置する（レイヤーは全面、本文コントロールは本文の矩形）。</summary>
    /// <param name="finalSize">最終的な領域。</param>
    /// <returns>配置した寸法。</returns>
    /// <remarks>
    /// <b>本文コントロールの位置は選択に依存する</b>: レイヤーを配置してから本文の矩形を問い合わせ、
    /// 最後に本文コントロールを置く。<br/>
    /// <b>ここでプロパティを書き換えない</b>: 配置の途中で <c>Width</c> や <c>Margin</c> を変えると
    /// レイアウトが収束せず <c>LayoutCycleException</c> で落ちる（実測）。 位置は
    /// <see cref="ArrangeOverride"/> の中では <c>Arrange</c> だけで与え、選択が変わったときの
    /// 置き直しは <see cref="SyncTextEditor"/> が（レイアウトの外で）要求する。
    /// </remarks>
    protected override Windows.Foundation.Size ArrangeOverride(Windows.Foundation.Size finalSize)
    {
        // 本文の矩形はレイヤーの実寸から決まるため、レイヤーを先に置いてから本文コントロールを置く
        _layer.Arrange(new Windows.Foundation.Rect(0, 0, finalSize.Width, finalSize.Height));

        var body = ResolveTextEditorRect();

        _textEditor.Arrange(new Windows.Foundation.Rect(
            body.X, body.Y, Math.Max(0, body.Width), Math.Max(0, body.Height)));

        return finalSize;
    }

    /// <summary>本文コントロールで本文が変わったら、編集セッション（文書）へ書き戻す。</summary>
    /// <remarks>
    /// <b>文書は編集セッションが単一所有する</b>: コントロールは入力の入口であり、確定した本文は
    /// セッションへ渡す（元に戻す・保存・他の表示は文書だけを見る）。 同じ本文なら何もしない
    /// （<see cref="SyncTextEditor"/> が文書から写した値を書き戻して往復しない）。
    /// </remarks>
    private void OnTextEditorChanged()
    {
        if (!_layer.IsEditing || _layer.Session.Selected is not BubbleAnnotation bubble)
        {
            return;
        }

        if (bubble.Text.Equals(_textEditor.RichTextValue))
        {
            return;
        }

        _layer.Session.CommitTextEdit();
    }

    /// <summary>書式バーを作る処理を取得または設定する（独自の GUI へ差し替える入口）。</summary>
    /// <value>既定は組み込みの書式バー（<see cref="StyledTextFormatBarFactory"/>）。</value>
    /// <remarks>
    /// <b>差し替えはいつでもできる</b>: 表示中なら作り直して出し直す（出す条件は変えない）。
    /// ホストに「出す前かどうか」を判断させると、判断を UI ごとに間違える（表示中に設定しただけで
    /// 例外になる）。 バーの寿命は本パネルが単一所有するため、作り直しも本パネルが行う。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><see langword="null"/> を設定した場合。</exception>
    public IStyledTextFormatBarFactory FormatBarFactory
    {
        get => _formatBarFactory;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (ReferenceEquals(_formatBarFactory, value))
            {
                return;
            }

            _layer.Logger.LogSettingChanged(
                nameof(FormatBarFactory), _formatBarFactory.GetType().Name, value.GetType().Name);
            _formatBarFactory = value;
            RebuildFormatBar();
        }
    }

    /// <summary>注釈の色選択（右クリックの外観と書式バー）のタブ構成を設定する処理を取得または設定する。</summary>
    /// <value>注釈向けの既定構成へ追加で適用する処理。 <see langword="null"/> で既定の構成に戻す。</value>
    /// <remarks>
    /// <b>利用側アプリからタブの表示を選べる</b>: 標準の「代表」タブや「Picker」タブを出す場合に、
    /// <see cref="EsUtil.Ui.WinUI3.ColorSelector.ColorSelectorControl"/> のタブ設定をここで指定する。
    /// 設定は右クリックの外観パネルと書式バーの両方へ適用する。
    /// </remarks>
    public Action<ColorSelectorControl>? ConfigureColorSelector
    {
        get => _configureColorSelector;
        set
        {
            if (ReferenceEquals(_configureColorSelector, value))
            {
                return;
            }

            _layer.Logger.LogSettingChanged(
                nameof(ConfigureColorSelector),
                _configureColorSelector?.GetType().Name ?? "既定",
                value?.GetType().Name ?? "既定");
            _configureColorSelector = value;
            _stylePanel.Close();
            RebuildFormatBar();
        }
    }

    /// <summary>色の選択のタブ構成を利用側アプリから設定する処理。</summary>
    private Action<ColorSelectorControl>? _configureColorSelector;

    /// <summary>書式バーの構成（フォントの一覧・色の選択）を取得する。</summary>
    /// <value>注釈の代表色を書式バーの色の選択へ渡す構成。</value>
    /// <remarks>出す項目は <see cref="FormatBarItems"/>、色の表記は <see cref="ColorTextFormat"/> が決める（本値の <c>Items</c> と <c>TextFormat</c> は使わない）。</remarks>
    public StyledTextFormatBarOptions FormatBarOptions { get; }

    /// <summary>書式バーに出す項目の組み合わせを取得または設定する。</summary>
    /// <value>既定はすべての項目を出す（<see cref="TextFormatBarItemVisibility.Default"/>）。</value>
    /// <remarks>
    /// <b>出さない項目は場所ごと詰める</b>: バーの幅は出す項目だけで決まる（空の枠を残さない）。<br/>
    /// <b>すべて出さない場合はバーを表示しない</b>: 操作できない枠だけが本文に重なるのを避ける。<br/>
    /// <b>差し替えはいつでもできる</b>: 表示中なら作り直して出し直す（出す条件は変えない。 詰めた幅も
    /// 測り直すため、空の枠は残らない）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><see langword="null"/> を設定した場合。</exception>
    public TextFormatBarItemVisibility FormatBarItems
    {
        get => _formatBarItems;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_formatBarItems == value)
            {
                return;
            }

            _layer.Logger.LogSettingChanged(
                nameof(FormatBarItems), DescribeItems(_formatBarItems), DescribeItems(value));
            _formatBarItems = value;
            _textEditor.FormatBarItems = value;
            RebuildFormatBar();
        }
    }

    /// <summary>書式バーを作り直し、いまの状態に合わせて出し直す。</summary>
    /// <remarks>
    /// <b>出したまま差し替えない</b>: 中身と位置が食い違うため、いったん閉じてから出す
    /// （閉じる・出すの判断は <see cref="UpdateFormatBarVisibility"/> が単一所有する。
    /// 詰めた幅の測り直しもそこで行われる）。
    /// </remarks>
    private void RebuildFormatBar()
    {
        _formatBarPanel.Close();
        _formatBar = CreateFormatBar();
        UpdateFormatBarVisibility();
    }

    /// <summary>出す項目の組み合わせをログ用の短い文字列へ整形する。</summary>
    /// <param name="items">出す項目の組み合わせ。</param>
    /// <returns>項目名を並べた文字列（すべて出さない場合は「なし」）。</returns>
    private static string DescribeItems(TextFormatBarItemVisibility items)
        => items.HasAny ? string.Join(",", items.VisibleItems) : "なし";

    /// <summary>書式バーを作り、本文へのフォーカスの戻し先を配線する。</summary>
    /// <returns>書式バー。</returns>
    private IStyledTextFormatBar CreateFormatBar()
    {
        var bar = _formatBarFactory.Create(new LayerFormatBarContext(_layer), FormatBarOptions with { Items = _formatBarItems });

        // **キーとフォーカスは本文コントロールが持つ**: バーは操作を転送し、適用後に本文へ戻すだけにする
        bar.SetKeyHandler(_textEditor.TryHandleEditingKey);
        bar.SetFocusRequest(() =>
        {
            if (_layer.IsEditing)
            {
                _textEditor.Focus(FocusState.Programmatic);
            }
        });
        bar.TextFormat = _layer.ColorTextFormat;
        return bar;
    }

    /// <summary>書式バーが書式を読み書きする相手（注釈の編集セッションへつなぐ）。</summary>
    /// <param name="layer">注釈のレイヤー。</param>
    private sealed class LayerFormatBarContext(AnnotationLayerControl layer) : ITextFormatBarContext
    {
        /// <inheritdoc/>
        public TextStyle SelectedTextStyle => layer.Session.SelectedTextStyle;

        /// <inheritdoc/>
        public bool HasSelection => layer.HasSelection;

        /// <inheritdoc/>
        public bool SelectedTextMatches(Func<TextStyle, bool> match) => layer.Session.SelectedTextMatches(match);

        /// <inheritdoc/>
        public bool TransformStyle(Func<TextStyle, TextStyle> transform) => layer.Session.TransformStyle(transform);

        /// <inheritdoc/>
        public bool ApplyStyle(TextStyle style) => layer.Session.ApplyStyle(style);
    }

    /// <summary>本文の表示を担うコントロールを取得する（テストと差し替えの入口）。</summary>
    internal StyledText.StyledTextControl TextEditor => _textEditor;

    /// <summary>本文コントロールの内容（本文・変換中の文字列・倍率）と位置を追随させる。</summary>
    /// <remarks>
    /// <b>本文はレイヤーが単一所有する</b>: コントロールは描画の入口であり、本文の値は編集セッションから
    /// 写す（同じ本文を 2 か所に持たない）。
    /// </remarks>
    internal void SyncTextEditor()
    {
        _textEditor.Editor = _layer.Session.Editor;
        _textEditor.LineHeightFactor = _layer.LineHeightFactor;

        if (_layer.Session.Selected is not BubbleAnnotation bubble)
        {
            HideTextEditor();
            return;
        }

        // **置く位置は選択に依存する**: 選択が変わったら配置し直す（し直さないと前の吹き出しの位置に残り、
        // 別の吹き出しの本文がそこへ描かれる）。
        var moved = !string.Equals(_syncedTextId, bubble.Id, StringComparison.Ordinal);
        _syncedTextId = bubble.Id;

        // **変換中の文字列は本文コントロールが描く**: 本文へ混ぜて渡すと二重になるため、
        // 本文は文書の値のまま渡し、変換中の文字列は PreeditText で別に渡す。
        _textEditor.RichTextValue = bubble.Text;
        _textEditor.SourceToClientScaling = _layer.SourceToClientScaling;
        _textEditor.Visibility = Visibility.Visible;

        // **編集中だけ入力を受ける**: 編集していない間はレイヤーが本文を描き、押下もレイヤーへ渡す
        _textEditor.IsInputEnabled = _layer.IsEditing;
        _textEditor.IsHitTestVisible = _layer.IsEditing;
        _textEditor.RefreshCaretBlink();

        // **編集中はフォーカスを本文コントロールへ保つ**: 再配置や書式バーの開閉でフォーカスが
        // 外れると、以降のキー入力が本文へ届かない（実測）。
        if (_layer.IsEditing && !_textEditor.HasInputFocus)
        {
            _ = _textEditor.Focus(FocusState.Programmatic);
        }

        // レイヤーは同じ本文を描かない（二重に描くと縁が太り、位置も二重に見える）
        _layer.ExternalTextId = bubble.Id;

        // 内容が同じでも位置がずれ得るため、選択が変わったときは必ず置き直す
        if (moved || _textEditor.ActualWidth <= 0)
        {
            _textEditor.InvalidateMeasure();
        }

        ArrangeTextEditor();
    }

    /// <summary>本文コントロールを隠し、レイヤーが本文を描く状態へ戻す。</summary>
    private void HideTextEditor()
    {
        if (_syncedTextId is null && _textEditor.Visibility == Visibility.Collapsed)
        {
            _layer.ExternalTextId = null;
            return;
        }

        _syncedTextId = null;
        _textEditor.Visibility = Visibility.Collapsed;
        _textEditor.IsInputEnabled = false;
        _textEditor.IsHitTestVisible = false;
        _layer.ExternalTextId = null;
        InvalidateMeasure();
    }

    /// <summary>本文コントロールを本文の矩形へ置き直す。</summary>
    /// <remarks>
    /// <b>プロパティを書き換えない</b>: 幅・高さ・余白を書き換えるとレイアウトがやり直され、
    /// 配置の途中で呼ばれたときにレイアウトが収束しない（実測）。 実際の配置は
    /// <see cref="ArrangeOverride"/> が <c>Arrange</c> で行い、ここでは置き直しだけを要求する。<br/>
    /// <b>自分も測り直す</b>: 隠れていた本文コントロールはレイアウトの対象から外れているため、
    /// 子だけを無効化しても配置が来ない（キャレットと選択範囲が出ない。実測）。
    /// </remarks>
    private void ArrangeTextEditor()
    {
        InvalidateMeasure();
        _textEditor.InvalidateArrange();
    }

    /// <summary>本文コントロールを置く矩形（このコントロールの座標の DIP）を求める。</summary>
    /// <returns>矩形。 本文を重ねていない場合は大きさ 0 の矩形。</returns>
    private Windows.Foundation.Rect ResolveTextEditorRect()
        => _textEditor.Visibility == Visibility.Visible
            && _layer.Session.Selected is BubbleAnnotation bubble
                ? _layer.GetClientRect(bubble.ResolveBodyRect())
                : default;
}
