using Microsoft.Extensions.Logging;
using Aprillz.MewUI;
using Aprillz.MewUI.Controls;
using Aprillz.MewUI.Rendering;
using EsUtil.Feature.StyledText;
using EsUtil.Feature.Marquee;
using EsUtil.Feature.Annotation.Logging;
using EsUtil.Platform.Core;
using EsUtil.Platform.Core.Coord;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core.Native;
using EsUtil.Platform.Core.Native.Win;
using EsUtil.Platform.Core.Palette;
using EsUtil.Platform.MewUI;
using EsUtil.Feature.Annotation.Core.Internal;
using EsUtil.Feature.Annotation.Presenter.Drawing;

namespace EsUtil.Feature.Annotation.MewUI;

/// <summary>画像の上へ注釈（枠線・吹き出し）を重ねるレイヤー コントロール（MewUI 版）。</summary>
/// <remarks>
/// <b>役割</b>: 画像の表示・注釈の描画・入力の受付を担う。 判断（当たり判定・折り返し・描画計画）は
/// <c>EsUtil.Feature.Annotation</c> が単一所有し、本クラスは自 UI の描画 API へ写すだけである。<br/>
/// <b>選択枠と 8 方向のハンドルは Marquee の提示層を再利用する</b>（枠・ハンドル・nudge・カーソルを 4 つの UI 版で揃えるため）。<br/>
/// <b>本文の編集はその場で行う</b>: 表示中のレイアウトのままキャレット・選択範囲を描いて入力する（入力欄を重ねない）。
/// 日本語入力（IME）の変換中文字列は文書へ入れず、キャレットの位置へ下線付きで描く。<br/>
/// <b>座標</b>: 注釈は元画像ピクセルで保持し、描画時は表示倍率で写す（画像へ焼き込まない）。
/// </remarks>
public sealed partial class AnnotationLayerControl : Panel
{
    /// <summary>しっぽのハンドルの半径（DIP。 描画と当たり判定で同じ値を使う）。</summary>
    private const double TailHandleRadiusDip = AnnotationHitTest.TailHandleRadiusDefault;

    /// <summary>注釈の描画計画を解決する提示層。</summary>
    private readonly AnnotationPresenter _presenter = new();

    /// <summary>文書・保存形式・ログの入口（提示層を共有する）。</summary>
    private readonly AnnotationCore _core;

    /// <summary>文書・選択・変更履歴・本文の編集状態を単一所有する編集セッション。</summary>
    private readonly AnnotationEditSession _session;

    /// <summary>選択枠・ハンドルを解決する Marquee の提示層。</summary>
    private readonly MarqueePresenter _marquee;

    /// <summary>カーソル操作（nudge のカーソル移動・非表示）。</summary>
    private readonly ICursorService _cursor = new WinCursorService();

    /// <summary>選択枠の外観（暗転・ラベル・マーカーは使わない）。</summary>
    private MarqueeAppearance _selectionAppearance = MarqueeAppearance.OutlineOnly;

    /// <summary>直近に描いた選択枠のハンドル（DIP。 ポインターの形を決めるのに使う）。</summary>
    private IReadOnlyList<EsRect>? _handleDipRects;

    /// <summary>しっぽの先端をドラッグ中かどうか。</summary>
    private bool _isDraggingTail;

    /// <summary>編集セッションと選択枠の選択状態を同期する。</summary>
    private readonly AnnotationMarqueeSelection _marqueeSelection;

    /// <summary>押下中に固定した変換（null は固定していない）。</summary>
    private AnnotationViewTransform? _frozenTransform;

    /// <summary>最後に観測したポインター位置（元画像ピクセル。 nudge の起点に使う）。</summary>
    private EsPoint _lastPointerSource;

    /// <summary>表示する画像（変換済み。 差し替え時に解放する）。</summary>
    private EsReadOnlyBitmap? _imageSource;

    /// <summary>変換した画像の元（画素を保持する）。</summary>
    private ImageSource? _decoded;

    /// <summary>描画に渡す画像。</summary>
    private IImage? _image;

    /// <summary>外観・書式の編集パネルを要求する（ホストが表示する）。</summary>
    public event EventHandler<AnnotationStyleEditorRequestedEventArgs>? StyleEditorRequested;

    /// <summary>外観フライアウトを出した位置（ローカル DIP）。</summary>
    private double _styleEditorX;

    /// <summary>外観フライアウトを出した位置（ローカル DIP）。</summary>
    private double _styleEditorY;

    /// <summary>文書が変わったときに発生する。</summary>
    public event EventHandler? DocumentChanged;

    /// <summary>選択が変わったときに発生する。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>注釈の無い場所の操作をプレビューへ渡すときに発生する。</summary>
    /// <remarks>
    /// <b>入力の所有者は本レイヤー</b>である: 注釈の無い場所の押下・ドラッグ・ホイールは、本イベントで
    /// ホストへ知らせ、ホストがプレビュー（ズーム・パン・自動切り出し）へ渡す。
    /// </remarks>
    public event EventHandler<AnnotationPreviewGestureEventArgs>? PreviewGestureRequested;

    /// <summary>注釈の無い場所が右クリックされたときに発生する（追加メニューを出す）。</summary>
    /// <remarks>メニューの見た目は UI ごとに異なるため、位置だけを知らせてホストが自分のメニューを出す。</remarks>
    public event EventHandler<AnnotationAddMenuRequestedEventArgs>? AddMenuRequested;

    /// <summary>注釈レイヤーを初期化する。</summary>
    public AnnotationLayerControl()
    {
        _core = new AnnotationCore(_presenter);
        _session = new AnnotationEditSession(new AnnotationDocument(1, 1), () => _core.Logger);
        _session.Subscribe(OnSessionChanged);
        Focusable = true;
        ClipToBounds = true;
        _marquee = new MarqueePresenter(new MarqueeEffects(this))
        {
            Appearance = _selectionAppearance,
        };
        _marquee.SetCoordTransform(CoordinateTransform);
        _marquee.Subscribe(OnMarqueeNotice);
        _marqueeSelection = new AnnotationMarqueeSelection(_session, new MarqueePort(this));
    }

    /// <summary>表示する画像を取得または設定する。</summary>
    /// <value>背景に表示する画像。 差し替えると変換を作り直す（破棄は本コントロールが行う）。</value>
    public EsReadOnlyBitmap? Source
    {
        get => _imageSource;
        set
        {
            if (ReferenceEquals(_imageSource, value))
            {
                return;
            }

            ReleaseImage();
            _imageSource = value;
            InvalidateVisual();
        }
    }

    /// <summary>画像を自分で描くかどうかを取得または設定する。</summary>
    /// <value>プレビューへ重ねるときは <see langword="false"/>（画像と影はプレビューが描く）。</value>
    public bool ShowImage
    {
        get => _showImage;
        set
        {
            if (_showImage == value)
            {
                return;
            }

            _showImage = value;
            InvalidateVisual();
        }
    }

    /// <summary>画像を自分で描くかどうか（プロパティの実体）。</summary>
    private bool _showImage = true;

    /// <summary>ホストから渡された画像の表示矩形（<see cref="ImageRectProvider"/> が無い場合だけ使う）。</summary>
    private EsRect? _previewImageRect;

    /// <summary>プレビュー内の画像の表示矩形（DIP）を取得する。</summary>
    /// <value>プレビューが画像を表示している矩形。 未設定の場合は自分の領域いっぱいへ中央寄せで表示する。</value>
    /// <remarks>
    /// <b>毎回ホストへ問い合わせる</b>: レイアウトの途中で取得した値は古くなる（レイアウト確定前に
    /// 取得すると、その後ウィンドウやツール バーの寸法が変わって画像の位置がずれる）。 値を持ち回すと
    /// 注釈だけが画像からずれるため、使うたびに取り直す。
    /// </remarks>
    public EsRect? PreviewImageRect
    {
        get => ImageRectProvider?.Invoke() ?? _previewImageRect;
        set
        {
            if (Nullable.Equals(_previewImageRect, value))
            {
                return;
            }

            _previewImageRect = value;
            InvalidateVisual();
        }
    }

    /// <summary>画像の表示矩形を取り直す関数（ホストが設定する）。</summary>
    /// <remarks>null の場合は <see cref="PreviewImageRect"/> へ設定した値を使う。</remarks>
    public Func<EsRect?>? ImageRectProvider { get; set; }

    /// <summary>指定した位置（DIP）を左上として枠線を追加する。</summary>
    /// <param name="dip">左上の位置（ローカル DIP）。</param>
    /// <returns>追加した注釈の識別子。</returns>
    public string AddFrameAt(EsPoint dip) => AddFrame(ResolveDefaultBounds(ToSourceDip(dip)));

    /// <summary>指定した位置（DIP）を左上として吹き出しを追加する。</summary>
    /// <param name="dip">左上の位置（ローカル DIP）。</param>
    /// <returns>追加した注釈の識別子。</returns>
    public string AddBubbleAt(EsPoint dip) => AddBubble(ResolveDefaultBounds(ToSourceDip(dip)), string.Empty);

    /// <summary>追加する注釈の既定の矩形を求める（指定した位置を左上にし、画像の内側へ収める）。</summary>
    /// <param name="sourcePoint">左上の位置（元画像ピクセル）。</param>
    /// <returns>画像の内側へ収めた矩形。</returns>
    private EsRect ResolveDefaultBounds(EsPoint sourcePoint)
        => AnnotationGeometry.ResolveDraftBounds(sourcePoint, new EsSize(SourcePixelWidth, SourcePixelHeight));

    /// <summary>注釈の無い場所でドラッグしている間かどうか（プレビューのパンへ渡す）。</summary>
    private bool _isPreviewDragging;

    /// <summary>指定した位置（DIP）に注釈があるかどうかを判定する（プレビューの入力を受け取るかの判断に使う）。</summary>
    /// <param name="dip">位置（ローカル DIP）。</param>
    /// <returns>注釈・ハンドル・しっぽの近くにある場合は <see langword="true"/>。</returns>
    public bool HitTest(EsPoint dip) => HitTestCore(dip.ToMewUIPoint());

    /// <summary>指定した位置（ローカル DIP）に注釈があるかどうかを判定する。</summary>
    /// <param name="dip">位置（ローカル DIP）。</param>
    /// <returns>注釈・ハンドル・しっぽの近くにある場合は <see langword="true"/>。</returns>
    private bool HitTestCore(Point dip) => ResolvePointerKind(dip) != AnnotationPointerKind.None;

    /// <summary>元画像の幅（ピクセル）を取得または設定する。</summary>
    public int SourcePixelWidth { get; set; } = 1;

    /// <summary>元画像の高さ（ピクセル）を取得または設定する。</summary>
    public int SourcePixelHeight { get; set; } = 1;

    /// <summary>選択中の注釈の識別子を取得または設定する。</summary>
    /// <remarks>設定すると本文の編集を終え、選択枠と書式の適用先を切り替える（規則は編集セッションが単一所有する）。</remarks>
    public string? SelectedId
    {
        get => _session.SelectedId;
        set => _session.SelectItem(value);
    }

    /// <summary>新規作成時の既定値を取得または設定する。</summary>
    /// <remarks><b>既存の注釈には影響しない</b>（各注釈が自分の外観・書式を持つ）。</remarks>
    public AnnotationDraftDefaults DraftDefaults
    {
        get => _session.DraftDefaults;
        set => _session.DraftDefaults = value;
    }

    /// <summary>色の入力欄へ出す表記を取得または設定する。</summary>
    /// <value>色名 + 不透明度（既定）またはカラーコード（<c>#AARRGGBB</c>）。</value>
    /// <remarks><b>保存値は表記に依らず <c>#AARRGGBB</c></b>である（表記は画面に出す文字列だけを決める）。</remarks>
    public ColorTextFormat ColorTextFormat { get; set; } = ColorTextFormat.NameWithAlpha;

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると出力しない。</value>
    /// <remarks>
    /// ログの定義はコアが単一所有する（<c>AnnotationLogMessage</c>）。 本コントロールは同じロガーを<br/>
    /// コアと提示層へ渡す（生成の記録・文書の読み書き・設定の変更が同じ出力先へ流れる）。
    /// </remarks>
    public ILogger Logger
    {
        get => _core.Logger;
        set => _core.Logger = value;
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[Annotation]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    public string? LogPrefix
    {
        get => _core.LogPrefix;
        set
        {
            _core.LogPrefix = value;
            _session.LogPrefix = value;
        }
    }
    /// <summary>行間の倍率を取得または設定する。</summary>
    public double LineHeightFactor
    {
        get => _presenter.LineHeightFactor;
        set
        {
            _presenter.LineHeightFactor = value;
            InvalidateVisual();
        }
    }

    /// <summary>注釈の文書を生成する。</summary>
    /// <param name="imageWidth">元画像の幅（ピクセル）。</param>
    /// <param name="imageHeight">元画像の高さ（ピクセル）。</param>
    /// <param name="imageFileName">元画像のファイル名。 null 可。</param>
    /// <returns>注釈を持たない文書。</returns>
    public AnnotationDocument CreateDocument(int imageWidth, int imageHeight, string? imageFileName = null)
        => _core.CreateDocument(imageWidth, imageHeight, imageFileName);

    /// <summary>枠線の注釈を生成する（文書へは追加しない）。</summary>
    /// <param name="document">対象の文書。</param>
    /// <param name="bounds">枠線の矩形（元画像ピクセル）。</param>
    /// <param name="defaults">新規作成時の既定値。</param>
    /// <returns>画像の内側に収まった枠線。</returns>
    public FrameAnnotation CreateFrame(AnnotationDocument document, EsRect bounds, AnnotationDraftDefaults? defaults = null)
        => _core.CreateFrame(document, bounds, defaults);

    /// <summary>吹き出しの注釈を生成する（文書へは追加しない）。</summary>
    /// <param name="document">対象の文書。</param>
    /// <param name="bounds">吹き出しの矩形（元画像ピクセル）。</param>
    /// <param name="text">吹き出しの本文。</param>
    /// <param name="defaults">新規作成時の既定値。</param>
    /// <param name="tail">しっぽの位置と形。 null 可。</param>
    /// <returns>画像の内側に収まった吹き出し。</returns>
    public BubbleAnnotation CreateBubble(
        AnnotationDocument document,
        EsRect bounds,
        RichText text,
        AnnotationDraftDefaults? defaults = null,
        BubbleTail? tail = null)
        => _core.CreateBubble(document, bounds, text, defaults, tail);

    /// <summary>注釈ファイルを読み込む。</summary>
    /// <param name="documentPath">注釈ファイルのパス。</param>
    /// <returns>読み込んだ文書。</returns>
    public AnnotationDocument LoadDocument(string documentPath) => _core.Load(documentPath);

    /// <summary>文書を注釈ファイルへ書き出す。</summary>
    /// <param name="documentPath">注釈ファイルのパス。</param>
    /// <param name="document">書き出す文書。</param>
    public void SaveDocument(string documentPath, AnnotationDocument document) => _core.Save(documentPath, document);

    /// <summary>元画像のパスから注釈ファイルへ書き出す。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <param name="document">書き出す文書。</param>
    public void SaveDocumentForImage(string imagePath, AnnotationDocument document) => _core.SaveForImage(imagePath, document);

    /// <summary>注釈の付随ファイルを書き出すか削除する。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <param name="document">書き出す文書。</param>
    /// <param name="saveComposedImage">合成画像を書き出す処理。</param>
    public void SaveOrRemoveCompanionFiles(string imagePath, AnnotationDocument document, Action saveComposedImage)
        => _core.SaveOrRemoveCompanionFiles(imagePath, document, saveComposedImage);

    /// <summary>元画像に付随する注釈ファイルと合成画像を削除する。</summary>
    /// <param name="imagePath">元画像のパス。</param>
    /// <returns>1 つ以上を削除した場合は true。</returns>
    public bool TryRemoveCompanionFiles(string imagePath) => _core.TryRemoveCompanionFiles(imagePath);

    /// <summary>本文の書式を適用する範囲（文字数）を取得する。</summary>
    /// <value>開始位置と長さ（0 起点）。 長さ 0 は選択なし。</value>
    /// <remarks>選択の指定は <see cref="Select(int, int)"/> で行う。</remarks>
    public (int Start, int Length) TextSelectionRange => _session.TextSelectionRange;

    /// <summary>本文の選択範囲を指定する（ホストが入力欄の選択位置を写すときに使う）。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 は選択なし）。</param>
    public void Select(int start, int length)
    {
        _session.Select(start, length);
        InvalidateVisual();
    }

    /// <summary>選択枠のハンドルを掴む半径（DIP）を取得または設定する。</summary>
    public double HandleHitRadius
    {
        get => _marquee.Options.HandleHitRadius;
        set
        {
            _marquee.Options = _marquee.Options with { HandleHitRadius = value };
            InvalidateVisual();
        }
    }

    /// <summary>選択枠のハンドルの一辺の大きさ（DIP）を取得または設定する。</summary>
    public double HandleSize
    {
        get => _marquee.Options.HandleSize;
        set
        {
            _marquee.Options = _marquee.Options with { HandleSize = value };
            InvalidateVisual();
        }
    }

    /// <summary>選択枠のハンドルの枠線の太さ（DIP）を取得または設定する。</summary>
    /// <value>既定は 1.5。</value>
    public double HandleBorderThickness
    {
        get => _marquee.Options.HandleBorderThickness;
        set
        {
            _marquee.Options = _marquee.Options with { HandleBorderThickness = value };
            InvalidateVisual();
        }
    }

    /// <summary>選択枠の外観（枠線・ハンドルの色と太さ）を取得または設定する。</summary>
    /// <value>外観。 既定は <see cref="MarqueeAppearance.OutlineOnly"/>（枠とハンドルだけを描く）。</value>
    /// <remarks>
    /// <b>枠線とハンドルの色・枠線の太さは本値が単一所有する</b>（注釈ごとの外観
    /// <see cref="AnnotationAppearance"/> とは別であり、既存の注釈の見た目は変わらない）。<br/>
    /// <b>暗転・ラベル・始点マーカーは常に出さない</b>（<see cref="MarqueeAppearance.AsOutlineOnly"/> で補正する）。
    /// ハンドルの大きさと掴む半径は <see cref="HandleSize"/> / <see cref="HandleHitRadius"/> が決める。
    /// </remarks>
    public MarqueeAppearance SelectionAppearance
    {
        get => _selectionAppearance;
        set
        {
            _marquee.Appearance = value.AsOutlineOnly();
            _selectionAppearance = _marquee.Appearance;
            InvalidateVisual();
        }
    }

    /// <summary>注釈の文書を取得または設定する。</summary>
    /// <remarks>差し替えると選択を解除し、変更履歴を空にする（別の画像の注釈を引き継がない）。</remarks>
    public AnnotationDocument Document
    {
        get => _session.Document;
        set
        {
            _session.Document = value;
            InvalidateVisual();
        }
    }

    /// <summary>選択中の注釈を取得する。</summary>
    public AnnotationItem? Selected => _session.Selected;

    /// <summary>今の状態で再描画する（ホストが画像の位置や表示倍率を変えたときに呼ぶ）。</summary>
    public void InvalidateRender() => InvalidateVisual();

    /// <summary>選択中の本文の書式を取得する（選択範囲の先頭の書式）。</summary>
    /// <remarks>選択が無い間は、書式バーで選んだ書式（以降の入力へ効く値）を返す。</remarks>
    public TextStyle SelectedTextStyle => _session.SelectedTextStyle;

    /// <summary>消しゴム（元に戻す）ができるかどうかを取得する。</summary>
    public bool CanUndo => _session.CanUndo;

    /// <summary>やり直しができるかどうかを取得する。</summary>
    public bool CanRedo => _session.CanRedo;

    /// <summary>枠線を追加する。</summary>
    /// <param name="bounds">位置と大きさ（元画像ピクセル）。</param>
    /// <returns>追加した注釈の識別子。</returns>
    /// <remarks>矩形はコア（<see cref="AnnotationGeometry.CreateFrame"/>）が画像の内側へ収める。</remarks>
    public string AddFrame(EsRect bounds) => _session.AddFrame(bounds);

    /// <summary>吹き出しを追加する。</summary>
    /// <param name="bounds">位置と大きさ（元画像ピクセル）。</param>
    /// <param name="text">本文。</param>
    /// <returns>追加した注釈の識別子。</returns>
    /// <remarks>矩形もしっぽの先端もコア（<see cref="AnnotationGeometry.CreateBubble"/>）が画像の内側へ収める。</remarks>
    public string AddBubble(EsRect bounds, string text) => _session.AddBubble(bounds, text);

    /// <summary>選択中の注釈を削除する。</summary>
    /// <returns>削除した場合は <see langword="true"/>。</returns>
    public bool TryDeleteSelected() => _session.TryDeleteSelected();

    /// <summary>選択中の吹き出しの本文を置き換える。</summary>
    /// <param name="text">新しい本文。</param>
    /// <returns>置き換えた場合は <see langword="true"/>。</returns>
    public bool TrySetSelectedText(string text) => _session.TrySetSelectedText(text);

    /// <summary>選択中の本文へ書式を適用する（<see cref="TextSelectionRange"/> の範囲）。</summary>
    /// <param name="style">書式。</param>
    /// <returns>選択範囲へ適用した場合は <see langword="true"/>。 選択が無く以降の入力へ回した場合は <see langword="false"/>。</returns>
    /// <remarks>
    /// <b>選択が無ければ以降の入力へ回す</b>: 既存の文字は変えず、次に入力する文字へ適用する
    /// （規則は `TextStyleEdit` と `TextEditState` が単一所有する）。
    /// </remarks>
    public bool TryApplyStyle(TextStyle style) => _session.TryApplyStyle(style);

    /// <summary>選択中の本文へ書式を適用する。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（0 は全体）。</param>
    /// <param name="style">書式。</param>
    /// <returns>適用した場合は <see langword="true"/>。</returns>
    public bool TryApplyStyle(int start, int length, TextStyle style)
        => _session.TryApplyStyle(start, length, style);

    /// <summary>選択中の本文の書式を変換する（<see cref="TextSelectionRange"/> の範囲）。</summary>
    /// <param name="transform">書式を変える処理。</param>
    /// <returns>選択範囲へ適用した場合は <see langword="true"/>。 選択が無く以降の入力へ回した場合は <see langword="false"/>。</returns>
    /// <remarks>
    /// <b>選択が無ければ以降の入力へ回す</b>: 変換の元になる書式は <see cref="SelectedTextStyle"/>（直前に入力した
    /// 文字の書式、または書式バーで選んだ書式）である。
    /// </remarks>
    public bool TryTransformStyle(Func<TextStyle, TextStyle> transform)
        => _session.TryTransformStyle(transform);

    /// <summary>選択中の本文の書式を変換する（指定した属性だけ変える）。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（0 は全体）。</param>
    /// <param name="transform">書式を変える処理。</param>
    /// <returns>適用した場合は <see langword="true"/>。</returns>
    public bool TryTransformStyle(int start, int length, Func<TextStyle, TextStyle> transform)
        => _session.TryTransformStyle(start, length, transform);

    /// <summary>選択中の注釈の外観（枠線・内側・角丸）を取得または設定する。</summary>
    /// <value>外観。 何も選んでいない場合は `null`。 設定するとその注釈の外観を差し替える。</value>
    /// <remarks>値の解決と適用の規則はコア（`AnnotationSelectionPresenter`）が単一所有する。</remarks>
    public AnnotationAppearance? SelectedAppearance
    {
        get => AnnotationSelectionPresenter.ResolveAppearance(_session.Document, _session.SelectedId);
        set
        {
            if (value is { } appearance)
            {
                _ = TryTransformSelectedAppearance(_ => appearance);
            }
        }
    }
    /// <summary>選択中の注釈の外観を差し替える。</summary>
    /// <param name="transform">外観を変える処理。</param>
    /// <returns>変えた場合は <see langword="true"/>。</returns>
    public bool TryTransformSelectedAppearance(Func<AnnotationAppearance, AnnotationAppearance> transform)
        => _session.TryTransformSelectedAppearance(transform);

    /// <summary>選択中の吹き出しの本文の余白を取得または設定する（元画像ピクセル）。</summary>
    /// <value>余白。 吹き出しを選んでいない場合は ``null``。 設定するとその吹き出しの余白を変える。</value>
    /// <remarks>値の解決と補正はコアが単一所有する（<see cref="AnnotationSelectionPresenter"/> / <see cref="AnnotationLimits"/>）。</remarks>
    public double? SelectedBodyPadding
    {
        get => AnnotationSelectionPresenter.ResolveBubble(_session.Document, _session.SelectedId)?.BodyPadding;
        set
        {
            if (value is { } padding)
            {
                _ = TrySetSelectedBodyPadding(padding);
            }
        }
    }

    /// <summary>選択中の吹き出しのしっぽの幅を取得または設定する（元画像ピクセル）。</summary>
    /// <value>幅。 吹き出しを選んでいない場合は ``null``。 設定するとその吹き出しのしっぽの幅を変える。</value>
    public double? SelectedTailWidth
    {
        get => AnnotationSelectionPresenter.ResolveBubble(_session.Document, _session.SelectedId)?.Tail.Width;
        set
        {
            if (value is { } width)
            {
                _ = TryTransformSelectedTail(tail => tail with { Width = width });
            }
        }
    }

    /// <summary>選択中の吹き出しのしっぽの辺を取得または設定する。</summary>
    /// <value>辺。 吹き出しを選んでいない場合は ``null``。 設定するとその吹き出しのしっぽの辺を変える。</value>
    public BubbleEdge? SelectedTailBaseEdge
    {
        get => AnnotationSelectionPresenter.ResolveBubble(_session.Document, _session.SelectedId)?.Tail.BaseEdge;
        set
        {
            if (value is { } edge)
            {
                _ = TryTransformSelectedTail(tail => tail with { BaseEdge = edge });
            }
        }
    }
    /// <summary>選択中の吹き出しの本文の余白を設定する。</summary>
    /// <param name="padding">余白（元画像ピクセル）。</param>
    /// <returns>変えた場合は <see langword="true"/>。</returns>
    public bool TrySetSelectedBodyPadding(double padding) => _session.TrySetSelectedBodyPadding(padding);

    /// <summary>選択中の吹き出しのしっぽを差し替える。</summary>
    /// <param name="transform">しっぽを変える処理。</param>
    /// <returns>変えた場合は <see langword="true"/>。</returns>
    /// <remarks>先端はコア（<see cref="AnnotationDocument.WithTail"/>）が画像の内側へ収める。</remarks>
    public bool TryTransformSelectedTail(Func<BubbleTail, BubbleTail> transform) => _session.TryTransformSelectedTail(transform);

    /// <summary>選択中の注釈を最前面へ移す。</summary>
    /// <returns>移した場合は <see langword="true"/>。</returns>
    public bool TryBringSelectedToFront() => _session.TryBringSelectedToFront();

    /// <summary>選択中の注釈を最背面へ移す。</summary>
    /// <returns>移した場合は <see langword="true"/>。</returns>
    public bool TrySendSelectedToBack() => _session.TrySendSelectedToBack();

    /// <summary>変更を元に戻す。</summary>
    /// <returns>戻した場合は <see langword="true"/>。</returns>
    public bool TryUndo() => _session.TryUndo();

    /// <summary>変更をやり直す。</summary>
    /// <returns>やり直した場合は <see langword="true"/>。</returns>
    public bool TryRedo() => _session.TryRedo();

    /// <summary>外観・書式の編集パネルを表示する（右クリックと同じ）。</summary>
    public void ShowStyleEditor()
    {
        if (Selected is null)
        {
            return;
        }

        Focus();
        RaiseStyleEditorRequested();
    }

    /// <summary>選択中の本文の矩形（DIP）を取得する。</summary>
    /// <returns>本文の矩形。 吹き出しを選んでいない場合は空の矩形。</returns>
    public EsRect GetSelectedBodyRect()
        => Selected is BubbleAnnotation bubble
            ? ResolveImageTransform().ToClient(bubble.ResolveBodyRect())
            : default;

    /// <summary>選択中の注釈の矩形（このコントロールの座標）を取得する。</summary>
    /// <returns>矩形。 選択していない場合は空。</returns>
    /// <remarks>
    /// <b>書式バーを注釈に被せないための対象矩形</b>である。 本文の矩形ではなく枠線を含む矩形を使う
    /// （本文で判定するとバーが枠線の上へ数ピクセル重なる）
    /// </remarks>
    public EsRect GetSelectedBoundsRect()
        => Selected is { } item ? ResolveImageTransform().ToClient(item.Bounds) : default;

    /// <summary>本文の描画を別のコントロールへ任せる吹き出しの識別子を取得または設定する。</summary>
    /// <value>本文編集コントロールが描く吹き出しの識別子。 無い場合は <see langword="null"/>。</value>
    /// <remarks>
    /// <b>本文の描画を 2 か所に持たない</b>: 本文編集コントロールを重ねている間は、本レイヤーは本文を描かない。
    /// </remarks>
    internal string? ExternalTextId
    {
        get => _externalTextId;
        set
        {
            if (string.Equals(_externalTextId, value, StringComparison.Ordinal))
            {
                return;
            }

            _externalTextId = value;
            InvalidateVisual();
        }
    }

    /// <summary>本文の描画を別のコントロールへ任せる吹き出しの識別子（保持する値）。</summary>
    private string? _externalTextId;

    /// <summary>編集の状態と文書を所有する編集セッションを取得する（本文編集コントロールと共有する）。</summary>
    internal AnnotationEditSession Session => _session;


    /// <summary>画像の表示倍率（元画像ピクセル → DIP）を取得する。</summary>
    internal double SourceToClientScaling => ResolveImageTransform().Scale;

    /// <summary>画像と注釈を元画像ピクセルの 1:1 で合成した画像を作る（保存用）。</summary>
    /// <returns>合成した画像。 破棄は呼び出し側。</returns>
    /// <remarks>
    /// <b>選択枠・ハンドル・キャレットは描かない</b>（編集中の一時的な表示であり、保存する絵ではない）。<br/>
    /// 形式は PNG になり、拡張子は呼び出し側が決める（コアの保存は拡張子が形式を決める）。<br/>
    /// <b>生成できない場合は例外</b>である（合成画像を書けなかったことを黙って握りつぶさない）。
    /// </remarks>
    /// <exception cref="InvalidOperationException">合成した画像の画素を読み出せなかった場合。</exception>
    public EsBitmap RenderComposedImage()
    {
        try
        {
            var width = Math.Max(1, SourcePixelWidth);
            var height = Math.Max(1, SourcePixelHeight);

            var factory = Application.DefaultGraphicsFactory;
            using var surface = factory.CreateSurface(RenderSurfaceDescriptor.CpuPixels(width, height, 1.0, true, "annotation"));
            using (var context = factory.CreateContext(surface))
            {
                context.BeginFrame(surface);
                DrawAll(context, includeSelection: false, scale: 1.0, offset: default);
                context.EndFrame();
            }

            var stride = width * 4;
            var pixels = new byte[stride * height];
            if (!factory.TryReadPixels(surface, pixels, stride))
            {
                throw new InvalidOperationException("合成した画像の画素を読み出せませんでした。");
            }

            return EsBitmap.FromPixelCopy(width, height, pixels);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            Logger.LogOperationError(ex, nameof(RenderComposedImage), prefix: _core.LogPrefix);
            throw;
        }
    }

    /// <summary>選択と本文の編集を解除する（注釈の外をクリックしたとき）。</summary>
    public void ClearSelection() => _session.SelectItem(null);


    /// <summary>編集セッションの変更をコントロールの状態とイベントへ反映する。</summary>
    /// <param name="change">変更の種類。</param>
    private void OnSessionChanged(AnnotationEditChange change)
    {
        // 選択枠の同期（編集中は解除・選択中は枠を出す）はコアの提示層が単一所有する
        _marqueeSelection.ApplyChange(change);

        if ((change & AnnotationEditChange.Editing) != 0)
        {
            if (!_session.IsEditing)
            {
                InvalidateVisual();
            }

            RaiseEditingChanged();
        }

        if ((change & AnnotationEditChange.Selection) != 0)
        {
            RaiseSelectionChanged();
        }

        if ((change & AnnotationEditChange.TextSelection) != 0)
        {
            RaiseTextSelectionChanged();
        }

        if ((change & AnnotationEditChange.Document) != 0)
        {
            RaiseDocumentChanged();
        }

        InvalidateVisual();
    }

    /// <summary>変換した画像を解放する。</summary>
    private void ReleaseImage()
    {
        _image?.Dispose();
        _image = null;
        _decoded?.Dispose();
        _decoded = null;
        _imageSource = null;
    }

    /// <summary>表示する画像を MewUI の画像として解決する（同じ画像なら作り直さない）。</summary>
    /// <returns>描画に渡す画像。 無い場合は <see langword="null"/>。</returns>
    private IImage? ResolveImage()
    {
        if (_image is not null)
        {
            return _imageSource is { IsDisposed: false } ? _image : null;
        }

        if (_imageSource is not { IsDisposed: false } bitmap)
        {
            return null;
        }

        _decoded = ImageSource.FromBgraPixels(bitmap.Width, bitmap.Height, bitmap.ReadOnlyPixels, hasAlpha: true);
        _image = _decoded.CreateImage(Application.DefaultGraphicsFactory);
        return _image;
    }

    /// <summary>画像の表示倍率と位置を求める（縦横比を保って中央に置く）。</summary>
    /// <returns>倍率と左上の位置（DIP）。</returns>
    /// <remarks>表示矩形の検証と変換の式は <see cref="AnnotationViewTransform"/> が単一所有する（UI ごとに書き写さない）。</remarks>
    private AnnotationViewTransform ResolveImageTransform()
        => AnnotationViewTransform.Resolve(
            new EsSize(RenderSize.Width, RenderSize.Height),
            new EsSize(SourcePixelWidth, SourcePixelHeight),
            PreviewImageRect is { Width: > 0, Height: > 0 } preview
                ? new EsRect(preview.X, preview.Y, preview.Width, preview.Height)
                : null);
    /// <summary>ローカル DIP を元画像ピクセルへ変換する。</summary>
    /// <param name="dip">ローカル DIP の座標。</param>
    /// <returns>元画像ピクセルの座標。</returns>
    /// <remarks>
    /// <b>押下中は変換を固定する</b>: ドラッグ中にホストが表示矩形を更新すると倍率が変わり、
    /// 注釈がカーソルからずれる。
    /// 押下時に決めた変換を解放まで使い続ける。
    /// </remarks>
    private EsPoint ToSource(Point dip) => ToSourceDip(new EsPoint(dip.X, dip.Y));

    /// <summary>ローカル DIP を元画像ピクセルへ変換する（コアの座標型で受け取る）。</summary>
    /// <param name="dip">ローカル DIP の座標。</param>
    /// <returns>元画像ピクセルの座標。</returns>
    private EsPoint ToSourceDip(EsPoint dip)
        => (_frozenTransform ?? ResolveImageTransform()).ToSource(dip);

    /// <summary>押下中に使う変換を固定する（押下のたびに呼ぶ）。</summary>
    private void FreezeTransform() => _frozenTransform = ResolveImageTransform();

    /// <summary>固定した変換を解除する（ポインターを離したら呼ぶ）。</summary>
    private void ReleaseTransform() => _frozenTransform = null;

    /// <summary>元画像ピクセルをローカル DIP へ変換する。</summary>
    /// <param name="source">元画像ピクセルの座標。</param>
    /// <returns>ローカル DIP の座標。</returns>
    private EsPoint ToClientDip(EsPoint source)
    {
        // **押下中は描画も固定した変換を使う**: 変換が途中で変わると、枠と注釈がカーソルからずれ、
        // ヒット判定とも食い違う。
        return (_frozenTransform ?? ResolveImageTransform()).ToClient(source);
    }

    /// <summary>Marquee へ渡す座標変換ポートを生成する。</summary>
    private ICoordTransform CoordinateTransform => new CoordTransform(
        dip => ToSource(dip.ToMewUIPoint()),
        ToClientDip,
        () => new EsSize(SourcePixelWidth, SourcePixelHeight));

    /// <summary>行の文字数を求める（区間の文字数の合計）。</summary>
    /// <param name="line">行。</param>
    /// <returns>文字数。</returns>
    /// <remarks>数え方はコアが単一所有する（<see cref="TextLineLayout.GetLength"/>）。</remarks>
    internal static int GetLineTextLength(TextLinePlan line) => TextLineLayout.GetLength(line);

    /// <summary><see cref="StyleEditorRequested"/> を発生させる。</summary>
    private void RaiseStyleEditorRequested()
        => StyleEditorRequested?.Invoke(this, new AnnotationStyleEditorRequestedEventArgs(_styleEditorX, _styleEditorY));

    /// <summary><see cref="AddMenuRequested"/> を発生させる。</summary>
    /// <param name="x">右クリックした位置（ローカル DIP）。</param>
    /// <param name="y">右クリックした位置（ローカル DIP）。</param>
    private void RaiseAddMenuRequested(double x, double y)
        => AddMenuRequested?.Invoke(this, new AnnotationAddMenuRequestedEventArgs(x, y));

    /// <summary><see cref="EditingChanged"/> を発生させる。</summary>
    private void RaiseEditingChanged() => EditingChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="SelectionChanged"/> を発生させる。</summary>
    private void RaiseSelectionChanged() => SelectionChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="TextSelectionChanged"/> を発生させる。</summary>
    private void RaiseTextSelectionChanged() => TextSelectionChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="DocumentChanged"/> を発生させる。</summary>
    private void RaiseDocumentChanged() => DocumentChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>選択枠を文書の選択へつなぐ窓口。</summary>
    /// <param name="owner">対象のレイヤー。</param>
    private sealed class MarqueePort(AnnotationLayerControl owner) : IAnnotationMarqueePort
    {
        /// <inheritdoc/>
        public void ClearSelection() => owner._marquee.ClearSelection();

        /// <inheritdoc/>
        public void SetSelection(EsRect rect) => owner._marquee.SetSelection(rect);
    }
}