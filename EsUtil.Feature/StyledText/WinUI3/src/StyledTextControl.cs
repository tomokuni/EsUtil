using EsUtil.Feature.StyledText.Logging;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.System;
using Windows.UI.Core;
using EsUtil.Feature.StyledText.WinUI3.Internal;

namespace EsUtil.Feature.StyledText.WinUI3;

/// <summary>本文を表示し、その場で編集するコントロール（表示と編集を 1 つの部品にまとめる）。</summary>
/// <remarks>
/// <b>表示と編集を分けない</b>: 入力欄を重ねる方法では、書式（run 単位の色・太字）が反映されず、
/// 書式バーを操作するたびにフォーカスと選択が外れる。 本コントロールは本文を <see cref="TextBlock"/> として
/// 並べ、キー入力のたびに本文を書き換える。<br/>
/// <b>規則は機能アセンブリの Core が単一所有する</b>: 本文の値とキャレット・選択・書式の適用は <see cref="TextEditor"/>（状態は <see cref="TextEditState"/>）、
/// キーの割り当ては <see cref="TextEditKeyMap"/>、折り返しと行の配置は <see cref="TextLayout"/> が決める。<br/>
/// <b>座標は元画像ピクセル</b>である: <see cref="SourceToClientScaling"/> で画面の DIP へ写す。
/// </remarks>
public sealed partial class StyledTextControl : Canvas
{
    /// <summary>組み込みの書式バーを作るファクトリーを作る。</summary>
    /// <returns>組み込みのバーを返すファクトリー。</returns>
    public static IStyledTextFormatBarFactory CreateDefaultFormatBarFactory()
        => new StyledTextFormatBarFactory();

    /// <summary>テンキーの 5（<c>VK_NUMPAD5</c>）のキー値。</summary>
    /// <remarks><see cref="VirtualKey"/> にテンキーの名前が無いため値をそのまま持つ（<c>VirtualKey.Number5</c> は上段の 5）。</remarks>
    private const VirtualKey Numpad5 = (VirtualKey)0x65;

    /// <summary>キャレットの点滅を進めるタイマー（編集中だけ動かす）。</summary>
    private readonly DispatcherTimer _caretTimer;

    /// <summary>本文の値と編集の状態（規則は機能アセンブリの Core が単一所有する）。</summary>
    private TextEditor _editor = new();

    /// <summary>選択した文字と貼り付ける文字列を読み書きする Windows のクリップボード。</summary>
    private readonly WinClipboard _clipboard = new();

    /// <summary>本文のテキスト要素を再利用するプール。</summary>
    private readonly List<TextBlock> _textBlocks = [];

    /// <summary>選択矩形の要素を再利用するプール。</summary>
    private readonly List<Rectangle> _selectionRects = [];

    /// <summary>キャレット矩形の要素を再利用する。</summary>
    private Rectangle? _caretRect;

    /// <summary>ログの出力先（既定は何も出力しない）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（編集器へ設定する値）。</summary>
    private string? _logPrefix;

    /// <summary>キャレットの点滅を始めた時刻。</summary>
    private DateTimeOffset _caretBlinkStart = DateTimeOffset.UtcNow;

    /// <summary>本文の編集と表示を担うコントロールを初期化する。</summary>
    public StyledTextControl()
    {
        IsTabStop = true;
        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
        _caretTimer = new Microsoft.UI.Xaml.DispatcherTimer { Interval = TextCaretBlink.Interval };
        _caretTimer.Tick += (_, _) =>
        {
            if (IsEditing)
            {
                Redraw();
            }
            else
            {
                _caretTimer.Stop();
            }
        };

        KeyDown += OnEditorKeyDown;
        PointerPressed += OnEditorPointerPressed;
        PointerMoved += OnEditorPointerMoved;
        PointerReleased += OnEditorPointerReleased;
        CharacterReceived += OnEditorCharacterReceived;
        GotFocus += OnEditorGotFocus;
        SizeChanged += (_, _) => Redraw();

        // **読み込まれたら書式バーを出し直す**: 読み込まれる前は XamlRoot が無く、ポップアップを
        // 出せない（実測）。 その間に選択が変わっていても、読み込まれた時点で追い付く
        Loaded += (_, _) => UpdateFormatBarHost();
    }

    /// <summary>表示する本文を取得または設定する。</summary>
    public RichText RichTextValue
    {
        get => _editor.Text;
        set
        {
            _editor.Text = value ?? RichText.Empty;
            Redraw();
        }
    }

    /// <summary>画面の DIP への倍率を取得または設定する。</summary>
    /// <value>元画像ピクセルから画面の DIP への倍率。 0 以下・非有限は 1 として扱う。</value>
    public double SourceToClientScaling { get; set; } = 1.0;

    /// <summary>行間の倍率を取得または設定する。</summary>
    /// <value>行間の倍率。 0 以下・非有限は 1 として扱う。</value>
    public double LineHeightFactor { get; set; } = 1.0;

    /// <summary>文字列と書式から実寸を測る関数を取得または設定する。</summary>
    /// <value>既定は XAML のテキスト エンジンで測る関数。</value>
    public Func<string, TextStyle, EsSize> TextMeasurer { get; set; } = RichTextPainter.Measure;

    /// <summary>本文の値と編集の状態を取得または設定する。</summary>
    /// <value>既定は本コントロールが作った実体。 ホストが既に編集器を持っている場合はその実体を設定する。</value>
    /// <remarks>
    /// <b>編集器を 2 つ持たない</b>: ホスト（注釈の編集セッションなど）が本文と状態を持っている場合は、
    /// 同じ実体を設定する（別の実体を持つとキャレットと本文が食い違う）。 状態（<see cref="TextEditState"/>）は
    /// 本プロパティの実体が持つため、個別に設定しない。
    /// </remarks>
    /// <exception cref="ArgumentNullException">設定する値が <see langword="null"/> の場合。</exception>
    public TextEditor Editor
    {
        get => _editor;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (ReferenceEquals(_editor, value))
            {
                return;
            }

            _editor = value;
            _editor.Logger = _log;
            // 接頭辞を設定していない場合は編集器の接頭辞へ触れない（プロセス共有の既定値を書き換えない）
            if (_logPrefix is not null)
            {
                _editor.LogPrefix = _logPrefix;
            }
            Redraw();
        }
    }

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると出力しない。</value>
    /// <remarks>定義はコアの <see cref="TextLogMessage"/> が単一所有する。 設定すると現在の設定値を 1 行記録する。</remarks>
    public ILogger Logger
    {
        get => _log;
        set
        {
            _log = value ?? NullLogger.Instance;
            _editor.Logger = _log;
            _log.LogControlCreated(SourceToClientScaling, LineHeightFactor, FormatBarHosting, prefix: _logPrefix);
        }
    }

    /// <summary>ログの接頭辞を取得または設定する（ロガーと一緒に設定する）。</summary>
    /// <value>接頭辞（例: <c>[StyledText]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    public string? LogPrefix
    {
        get => _logPrefix ?? _editor.LogPrefix;
        set
        {
            _logPrefix = value;
            _editor.LogPrefix = value;
        }
    }

    /// <summary>IME の変換中の文字列を取得または設定する（本文へは入れない）。</summary>
    public string PreeditText
    {
        get => _editor.PreeditText;
        set
        {
            var next = value ?? string.Empty;
            if (string.Equals(_editor.PreeditText, next, StringComparison.Ordinal))
            {
                return;
            }

            _editor.PreeditText = next;
            Redraw();
        }
    }

    /// <summary>本文を編集中かどうかを取得する。</summary>
    public bool IsEditing => _editor.IsEditing;

    /// <summary>編集中に書式バーを自動で表示するかどうかを取得または設定する。</summary>
    /// <value>自動で表示する場合は <see langword="true"/>（既定）。 ホストが独自にバーを出す場合は <see langword="false"/>。</value>
    /// <remarks>
    /// <b>表示の判断は <see cref="ShouldShowFormatBar"/> が持つ</b>: 自動表示が有効でも、1 文字以上を選ぶまでは
    /// 表示しない（適用先が決まらないため）。 ホスト（注釈のパネルなど）は本プロパティを読んでバーを出し入れする。
    /// </remarks>
    public bool ShowFormatBarWhileEditing
    {
        get => _showFormatBarWhileEditing;
        set
        {
            if (_showFormatBarWhileEditing == value)
            {
                return;
            }

            _log.LogSettingChanged(nameof(ShowFormatBarWhileEditing), _showFormatBarWhileEditing, value, prefix: _logPrefix);
            _showFormatBarWhileEditing = value;
            UpdateFormatBarHost();
        }
    }

    /// <summary>編集中に書式バーを自動で表示するか（保持する値）。</summary>
    private bool _showFormatBarWhileEditing = true;

    /// <summary>いま書式バーを表示すべきかどうかを取得する。</summary>
    /// <value>編集中で、自動表示が有効で、1 文字以上を選んでおり、出す項目がある場合は <see langword="true"/>。</value>
    /// <remarks>判定の規則は <see cref="TextFormatBarVisibility.ShouldShow"/> が単一所有する（4 つの UI 版で共有する）。</remarks>
    public bool ShouldShowFormatBar
        => TextFormatBarVisibility.ShouldShow(ShowFormatBarWhileEditing, IsEditing, SelectionLength, FormatBarItems);

    /// <summary>書式バーに出す項目の組み合わせを取得または設定する。</summary>
    /// <value>既定はすべての項目を出す（<see cref="TextFormatBarItemVisibility.Default"/>）。</value>
    /// <remarks>
    /// <b>すべて出さない場合はバーを表示しない</b>: 空のバーを出すと、操作できない枠だけが本文に重なる
    /// （判定は <see cref="ShouldShowFormatBar"/>）。<br/>
    /// <b>バーは本コントロールが作り直す</b>: ホストが置く場合（<see cref="TextFormatBarHosting.Custom"/>）は
    /// <see cref="FormatBar"/> の <c>View</c> を置き直せばよい。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><see langword="null"/> を設定した場合。</exception>
    public TextFormatBarItemVisibility FormatBarItems
    {
        get => _formatBarItems;
        set
        {
            var items = value ?? throw new ArgumentNullException(nameof(value));
            if (_formatBarItems == items)
            {
                return;
            }

            _log.LogSettingChanged(nameof(FormatBarItems), _formatBarItems, items, prefix: _logPrefix);
            _formatBarItems = items;
            RebuildFormatBar();
            UpdateFormatBarHost();
        }
    }

    /// <summary>書式バーをどこへ出すかを取得または設定する。</summary>
    /// <value>既定はホストが置く <see cref="TextFormatBarHosting.Custom"/>。</value>
    /// <remarks>
    /// <b>バーはどちらの場合も本コントロールが持つ</b>: 生成・項目の反映・キーとフォーカスの転送・内容の更新は
    /// 本コントロールが行う（<see cref="FormatBar"/>）。 本値が決めるのは画面要素をどこへ置くかだけである。
    /// </remarks>
    public TextFormatBarHosting FormatBarHosting
    {
        get => _formatBarHosting;
        set
        {
            if (_formatBarHosting == value)
            {
                return;
            }

            _log.LogSettingChanged(nameof(FormatBarHosting), _formatBarHosting.ToString(), value.ToString(), prefix: _logPrefix);
            _formatBarHosting = value;
            if (value != TextFormatBarHosting.Popup)
            {
                _formatBarHost?.Close();
            }

            UpdateFormatBarHost();
        }
    }

    /// <summary>書式バーを作る処理を取得または設定する（独自の GUI へ差し替える入口）。</summary>
    /// <value>既定は組み込みの書式バー。</value>
    /// <remarks>差し替えるとバーを作り直す（表示中なら新しいバーへ差し替わる）。</remarks>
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

            _formatBarFactory = value;
            RebuildFormatBar();
            UpdateFormatBarHost();
        }
    }

    /// <summary>書式バーの構成（フォントの一覧・色の選択・色の表記）を取得または設定する。</summary>
    /// <value>既定の構成。</value>
    /// <remarks>差し替えるとバーを作り直す（表示中なら新しい構成のバーへ差し替わる）。</remarks>
    /// <exception cref="ArgumentNullException"><see langword="null"/> を設定した場合。</exception>
    public StyledTextFormatBarOptions FormatBarOptions
    {
        get => _formatBarOptions;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_formatBarOptions == value)
            {
                return;
            }

            _formatBarOptions = value;
            RebuildFormatBar();
            UpdateFormatBarHost();
        }
    }

    /// <summary>書式バーを取得する（本コントロールが単一所有する実体）。</summary>
    /// <value>初回の取得で作り、<see cref="FormatBarItems"/> などの変更で作り直される。</value>
    /// <remarks>ホストは <c>FormatBar.View</c> を置くだけでよい（配線は本コントロールが行う）。</remarks>
    public IStyledTextFormatBar FormatBar => _formatBar ??= CreateFormatBar();

    /// <summary>書式バーをポップアップで表示中かどうかを取得する。</summary>
    /// <value>表示中の場合は <see langword="true"/>（<see cref="TextFormatBarHosting.Custom"/> のときは常に <see langword="false"/>）。</value>
    public bool IsFormatBarOpen => _formatBarHost?.IsOpen ?? false;

    /// <summary>書式バーに出す項目の組み合わせ（保持する値）。</summary>
    private TextFormatBarItemVisibility _formatBarItems = TextFormatBarItemVisibility.Default;

    /// <summary>書式バーをどこへ出すか（保持する値）。</summary>
    private TextFormatBarHosting _formatBarHosting = TextFormatBarHosting.Custom;

    /// <summary>書式バーを作る処理（保持する値）。</summary>
    private IStyledTextFormatBarFactory _formatBarFactory = CreateDefaultFormatBarFactory();

    /// <summary>書式バーの構成（保持する値）。</summary>
    private StyledTextFormatBarOptions _formatBarOptions = new();

    /// <summary>本コントロールが所有する書式バー（初回の取得で作る）。</summary>
    private IStyledTextFormatBar? _formatBar;

    /// <summary>書式バーをポップアップで出す処理（<see cref="TextFormatBarHosting.Popup"/> のときだけ作る）。</summary>
    private StyledTextFormatBarPopup? _formatBarHost;

    /// <summary>書式バーを作る（キーとフォーカスの転送を配線する）。</summary>
    /// <returns>作ったバー。</returns>
    private IStyledTextFormatBar CreateFormatBar()
    {
        var bar = _formatBarFactory.Create(
            new StyledTextFormatBarContext(this), _formatBarOptions with { Items = _formatBarItems });

        // **キー操作とフォーカスは本コントロールが持つ**: バーは操作を転送し、適用後に本文へ戻すだけにする
        bar.SetKeyHandler(TryHandleEditingKey);
        bar.SetFocusRequest(() =>
        {
            if (!IsInputEnabled)
            {
                return;
            }

            // **編集中は IME の受け口へ戻す**: 本コントロールがフォーカスを取ると IME の宛先が
            // 無くなり、次の文字が変換されずに ASCII のまま本文へ入る（実測）。
            if (IsEditing)
            {
                FocusImeSink();
                return;
            }

            Focus(FocusState.Programmatic);
        });
        return bar;
    }

    /// <summary>書式バーを作り直す（出す項目・生成・構成の変更を反映する）。</summary>
    private void RebuildFormatBar()
    {
        if (_formatBar is null)
        {
            return;
        }

        _formatBar = CreateFormatBar();
    }

    /// <summary>書式バーの内容と、ポップアップの出し入れを、いまの状態に合わせて更新する。</summary>
    private void UpdateFormatBarHost()
    {
        if (_formatBarHosting == TextFormatBarHosting.Popup)
        {
            _formatBarHost ??= new StyledTextFormatBarPopup(this);
            _formatBarHost.Update();
            return;
        }

        _formatBar?.RefreshState();
    }


    /// <summary>選択範囲の矩形（このコントロールの座標の DIP）を取得する。</summary>
    /// <value>選択範囲の外接矩形。 選択が無い・解決できない場合は <see cref="CaretRect"/>。</value>
    internal Windows.Foundation.Rect SelectionBounds
    {
        get
        {
            if (SelectionLength <= 0 || ResolveLineIndex() is not { } index)
            {
                return CaretRect;
            }

            var rects = index.ResolveSelectionRects(SelectionStart, SelectionEnd, TextMeasurer);
            if (rects.Count == 0)
            {
                return CaretRect;
            }

            var scale = ResolveScale();
            var left = double.MaxValue;
            var top = double.MaxValue;
            var right = double.MinValue;
            var bottom = double.MinValue;
            foreach (var rect in rects)
            {
                left = Math.Min(left, rect.X);
                top = Math.Min(top, rect.Y);
                right = Math.Max(right, rect.X + rect.Width);
                bottom = Math.Max(bottom, rect.Y + rect.Height);
            }

            return new Windows.Foundation.Rect(
                left * scale, top * scale, (right - left) * scale, (bottom - top) * scale);
        }
    }

    /// <summary>入力を受け付けるかどうかを取得または設定する。</summary>
    /// <value>入力を受け付ける場合は <see langword="true"/>（既定）。 表示専用にする場合は <see langword="false"/>。</value>
    /// <remarks>
    /// <b>ホストが入力を所有する場合に使う</b>: 注釈のレイヤーのように入力とフォーカスを自分で持つホストへ
    /// 重ねるとき、本コントロールがフォーカスを奪うとキーと IME の宛先が変わってしまう。
    /// </remarks>
    public bool IsInputEnabled { get; set; } = true;

    /// <summary>キャレットの位置（文字数）を取得する。</summary>
    public int CaretIndex => _editor.CaretIndex;

    /// <summary>選択範囲の開始位置（文字数）を取得する。</summary>
    public int SelectionStart => _editor.SelectionStart;

    /// <summary>選択範囲の終了位置（文字数）を取得する。</summary>
    public int SelectionEnd => _editor.SelectionEnd;

    /// <summary>選択範囲の長さ（文字数）を取得する。</summary>
    public int SelectionLength => _editor.SelectionLength;

    /// <summary>本文の文字を選んでいるかどうかを取得する。</summary>
    public bool HasSelection => _editor.HasSelection;

    /// <summary>書式バーへ表示する書式を取得する（選択が無い間は覚えた書式）。</summary>
    public TextStyle SelectedTextStyle => _editor.SelectedTextStyle;

    /// <summary>本文を書き換えたときに発生する。</summary>
    public event EventHandler? RichTextChanged;

    /// <summary>キャレットまたは選択範囲が変わったときに発生する。</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>編集の開始・終了で発生する。</summary>
    public event EventHandler? EditingChanged;

    /// <summary>本文の編集を始める（キャレットを本文の末尾へ置く）。</summary>
    public void BeginEdit()
    {
        if (!IsInputEnabled)
        {
            return;
        }

        if (_editor.BeginEdit() == TextEditChange.None)
        {
            FocusImeSink();
            return;
        }

        FocusImeSink();
        RestartCaretBlink();
        ApplyChange(TextEditChange.Editing | TextEditChange.Selection);
    }

    /// <summary>本文の編集を終える（内容は既に <see cref="RichTextValue"/> へ入っている）。</summary>
    public void EndEdit()
    {
        if (_editor.EndEdit() == TextEditChange.None)
        {
            return;
        }

        _caretTimer.Stop();
        ReleaseImeSink();
        ApplyChange(TextEditChange.Editing | TextEditChange.Selection);
    }

    /// <summary>選択範囲を指定する。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 は選択なし）。</param>
    public void Select(int start, int length) => ApplyChange(_editor.Select(start, length));

    /// <summary>本文をすべて選択する。</summary>
    public void SelectAll() => ApplyChange(_editor.SelectAll());

    /// <summary>キャレットを指定位置へ移す。</summary>
    /// <param name="index">移動先（文字数）。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    public void MoveCaret(int index, TextSelectionMode selectionMode) => ApplyChange(_editor.MoveCaret(index, selectionMode));

    /// <summary>キャレットを前後の 1 クラスタへ移す（選択があるときは選択の端へ畳む）。</summary>
    /// <param name="direction">移動する向き（負は左、正は右）。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    public void MoveCaretByCluster(int direction, TextSelectionMode selectionMode)
        => ApplyChange(_editor.MoveCaretByCluster(direction, selectionMode));

    /// <summary>キャレットを上下の行の同じ桁へ移す。</summary>
    /// <param name="delta">移動する行数。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    public void MoveCaretByLine(int delta, TextSelectionMode selectionMode)
        => ApplyChange(_editor.MoveCaretByLine(ResolveLineIndex(), delta, selectionMode));

    /// <summary>キャレットを行の先頭・末尾へ移す。</summary>
    /// <param name="edge">行の先頭または末尾。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    public void MoveCaretToLineEdge(TextLineEdge edge, TextSelectionMode selectionMode)
        => ApplyChange(_editor.MoveCaretToLineEdge(ResolveLineIndex(), edge, selectionMode));

    /// <summary>位置（元画像ピクセル）に最も近い文字位置へキャレットを移す。</summary>
    /// <param name="point">位置（元画像ピクセル）。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    public void SetCaretFromPoint(EsPoint point, TextSelectionMode selectionMode)
    {
        if (ResolveLineIndex() is not { } index)
        {
            return;
        }

        ApplyChange(_editor.SetCaretFromPoint(index, point, selectionMode, TextMeasurer));
    }

    /// <summary>選択範囲を文字列で置き換える（選択が無ければ挿入）。</summary>
    /// <param name="text">挿入する文字列（空なら削除）。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryReplaceSelection(string text) => IsTextChanged(_editor.ReplaceSelection(text));

    /// <summary>指定した範囲を文字列で置き換える。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="end">終了位置（文字数）。</param>
    /// <param name="text">置き換える文字列（空なら削除）。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryReplaceRange(int start, int end, string text) => IsTextChanged(_editor.ReplaceRange(start, end, text));

    /// <summary>選択範囲、またはキャレットの前後の 1 クラスタを削除する。</summary>
    /// <param name="direction">キャレットの前方または後方を削除する方向。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryDeleteAtCaret(TextDeleteDirection direction) => IsTextChanged(_editor.DeleteAtCaret(direction));

    /// <summary>選択範囲の書式を丸ごと適用する（選択が無ければ以降の入力へ回す）。</summary>
    /// <param name="style">適用する書式。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryApplyStyle(TextStyle style) => IsTextChanged(_editor.ApplyStyle(style));

    /// <summary>指定した範囲の書式を丸ごと適用する。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 以下は本文全体）。</param>
    /// <param name="style">適用する書式。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryApplyStyle(int start, int length, TextStyle style)
        => IsTextChanged(_editor.ApplyStyle(start, length, style));

    /// <summary>選択範囲の書式を 1 属性だけ変換する（選択が無ければ以降の入力へ回す）。</summary>
    /// <param name="transform">現在の書式を受け取って新しい書式を返す関数。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryTransformStyle(Func<TextStyle, TextStyle> transform)
        => IsTextChanged(_editor.TransformStyle(transform));

    /// <summary>指定した範囲の書式を 1 属性だけ変換する。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 以下は本文全体）。</param>
    /// <param name="transform">現在の書式を受け取って新しい書式を返す関数。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryTransformStyle(int start, int length, Func<TextStyle, TextStyle> transform)
        => IsTextChanged(_editor.TransformStyle(start, length, transform));

    /// <summary>選択範囲の文字がすべて条件を満たすかどうかを取得する。</summary>
    /// <param name="match">書式が条件を満たすかどうかを返す関数。</param>
    /// <returns>すべて満たす場合は <see langword="true"/>。</returns>
    public bool MatchesSelectedText(Func<TextStyle, bool> match) => _editor.MatchesSelectedText(match);

    /// <summary>選択中の文字列を取得する。</summary>
    /// <returns>選択中の文字列（選択が無い場合は空）。</returns>
    public string GetSelectedText() => _editor.GetSelectedText();

    /// <summary>選択中の文字列をクリップボードへコピーし、成功判定を返す。</summary>
    /// <returns>コピーを完了できた場合は <see langword="true"/>。</returns>
    public async Task<bool> TryCopyAsync()
    {
        var text = GetSelectedText();
        if (text.Length == 0)
        {
            return false;
        }

        var caret = CaretIndex;
        var selectionStart = SelectionStart;
        var selectionLength = SelectionLength;
        var wrote = await _editor.TryCopyAsync(
            selectedText => Task.FromResult(_clipboard.TryWriteText(selectedText))).ConfigureAwait(true);
        if (wrote)
        {
            _log.LogTextOperation("コピー", caret, selectionStart, selectionLength, text, prefix: _logPrefix);
        }

        return wrote;
    }

    /// <summary>選択中の文字列を切り取り、成功判定を返す。</summary>
    /// <returns>切り取りを完了できた場合は <see langword="true"/>。</returns>
    public async Task<bool> TryCutAsync()
    {
        var text = GetSelectedText();
        if (text.Length == 0)
        {
            return false;
        }

        var caret = CaretIndex;
        var selectionStart = SelectionStart;
        var selectionLength = SelectionLength;
        var cut = await _editor.TryCutAsync(
            selectedText => Task.FromResult(_clipboard.TryWriteText(selectedText))).ConfigureAwait(true);
        if (cut)
        {
            _log.LogTextOperation("切り取り", caret, selectionStart, selectionLength, text, prefix: _logPrefix);
        }

        return cut;
    }

    /// <summary>クリップボードの文字列を挿入する。</summary>
    /// <returns>挿入した文字列（貼り付ける文字列が無い場合は <see langword="null"/>）。</returns>
    public Task<string?> PasteAsync()
    {
        var text = _clipboard.TryReadText(out var value) ? value : null;
        if (string.IsNullOrEmpty(text))
        {
            return Task.FromResult<string?>(null);
        }

        var caret = CaretIndex;
        var selectionStart = SelectionStart;
        var selectionLength = SelectionLength;
        var normalized = EsUtil.Feature.StyledText.TextInput.Normalize(text);
        TryReplaceSelection(normalized);
        _log.LogTextOperation("貼り付け", caret, selectionStart, selectionLength, normalized, prefix: _logPrefix);
        return Task.FromResult<string?>(normalized);
    }

    /// <summary>キャレットの矩形（このコントロールの座標の DIP）を取得する。</summary>
    internal Windows.Foundation.Rect CaretRect
    {
        get
        {
            if (_editor.ResolveCaretRect(ResolveBodySize(), TextMeasurer, LineHeightFactor) is not { } caret)
            {
                return default;
            }

            var scale = ResolveScale();
            return new Windows.Foundation.Rect(
                caret.X * scale,
                caret.Y * scale,
                TextEditorAppearance.CaretThicknessDip,
                caret.Height * scale);
        }
    }

    /// <summary>キャレットの点滅を点灯から始め直す（ホストが入力を持つ場合に呼ぶ）。</summary>
    public void RefreshCaretBlink()
    {
        if (IsEditing)
        {
            RestartCaretBlink();
            Redraw();
        }
    }

    /// <summary>本文・選択範囲・キャレットを並べ直す（子要素はすべて作り直す）。</summary>
    private void Redraw()
    {
        RemoveVisualChildren();
        var scale = ResolveScale();
        var textIndex = 0;
        var selectionIndex = 0;

        // **変換中の文字列も本文として描く**（重ねて描くと既存の文字と二重になる）
        var lines = ResolveLines();
        foreach (var line in lines)
        {
            foreach (var segment in line.Segments)
            {
                var text = textIndex < _textBlocks.Count
                    ? _textBlocks[textIndex]
                    : AddTextBlockPool();
                RichTextPainter.ApplyText(text, segment, scale);
                SetLeft(text, segment.Bounds.X * scale);
                SetTop(text, RichTextPainter.ResolveTextTop(line, segment) * scale);
                Children.Add(text);
                textIndex++;
            }
        }

        if (!IsEditing || TextLineIndex.Create(lines, DisplayText.PlainText) is not { } index)
        {
            return;
        }

        var selectionBrush = RichTextPainter.ToBrush(TextEditorAppearance.SelectionColor);
        foreach (var rect in index.ResolveSelectionRects(SelectionStart, SelectionEnd, TextMeasurer))
        {
            var selection = selectionIndex < _selectionRects.Count
                ? _selectionRects[selectionIndex]
                : AddSelectionRectPool();
            selection.Width = rect.Width * scale;
            selection.Height = rect.Height * scale;
            selection.Fill = selectionBrush;
            selection.IsHitTestVisible = false;
            SetLeft(selection, rect.X * scale);
            SetTop(selection, rect.Y * scale);
            Children.Add(selection);
            selectionIndex++;
        }

        // **変換中はキャレットを変換中の文字列の末尾へ置く**
        if (index.ResolveCaret(_editor.DisplayCaretIndex, TextMeasurer) is not { } caret || !IsCaretVisible)
        {
            return;
        }

        var caretShape = _caretRect ??= new Rectangle { IsHitTestVisible = false };
        caretShape.Width = TextEditorAppearance.CaretThicknessDip;
        caretShape.Height = caret.Height * scale;
        caretShape.Fill = RichTextPainter.ToBrush(TextEditorAppearance.CaretColor);
        SetLeft(caretShape, caret.X * scale);
        SetTop(caretShape, caret.Y * scale);
        Children.Add(caretShape);
    }

    /// <summary>テキスト要素のプールから要素を取得する。</summary>
    /// <returns>再利用可能なテキスト要素。</returns>
    private TextBlock AddTextBlockPool()
    {
        var text = new TextBlock();
        _textBlocks.Add(text);
        return text;
    }

    /// <summary>選択矩形のプールから要素を取得する。</summary>
    /// <returns>再利用可能な矩形要素。</returns>
    private Rectangle AddSelectionRectPool()
    {
        var rect = new Rectangle();
        _selectionRects.Add(rect);
        return rect;
    }

    /// <summary>本文・選択範囲・キャレットの要素だけを消す（IME の受け口は残す）。</summary>
    /// <remarks>
    /// <b>受け口を消してはいけない</b>: 子をすべて消すと入力の受け口も木から外れてフォーカスが
    /// 外れ、変換が始まらなくなる（ローマ字が変換されず ASCII のまま本文へ入る）。
    /// 受け口は作り直さずに残し、描画の要素だけを消す。
    /// </remarks>
    private void RemoveVisualChildren()
    {
        for (var index = Children.Count - 1; index >= 0; index--)
        {
            if (!ReferenceEquals(Children[index], _imeSink))
            {
                Children.RemoveAt(index);
            }
        }
    }

    /// <summary>描画に使う本文を取得する（変換中の文字列を含む）。</summary>
    /// <value>変換中でなければ <see cref="RichTextValue"/>。 変換中は変換中の文字列を入れた描画用の値。</value>
    /// <remarks>
    /// <b>変換中の文字列は本文へ入れない</b>: 表示だけに入れる（確定したときだけ本文が変わる）。
    /// 入れないと、入力中の文字が表示されず「入力が反映されていない」ように見える。
    /// </remarks>
    internal RichText DisplayText => _editor.DisplayText;

    /// <summary>本文の領域（元画像ピクセル）を取得する。</summary>
    /// <returns>本文の領域。</returns>
    private EsSize ResolveBodySize()
    {
        var scale = ResolveScale();
        return new EsSize(ActualWidth / scale, ActualHeight / scale);
    }

    /// <summary>本文を折り返して行へ配置する（表示と編集で同じ結果を使う）。</summary>
    /// <returns>行の並び（大きさが 0 の場合は空）。</returns>
    private IReadOnlyList<TextLinePlan> ResolveLines()
        => _editor.ResolveLines(ResolveBodySize(), TextMeasurer, LineHeightFactor);

    /// <summary>行と文字位置の対応を作る。</summary>
    /// <returns>対応。 行が無い場合は <see langword="null"/>。</returns>
    /// <remarks>
    /// <b>表示と同じ本文で作る</b>: 変換中の文字列を入れないと、キャレットの位置が確定後の位置と食い違う。
    /// </remarks>
    private TextLineIndex? ResolveLineIndex()
        => _editor.ResolveLineIndex(ResolveBodySize(), TextMeasurer, LineHeightFactor);

    /// <summary>表示倍率を取得する（無効な値は基準値へ正規化する）。</summary>
    /// <returns>表示倍率。</returns>
    /// <remarks>正規化の規則は <see cref="EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling"/> が単一所有する。</remarks>
    private double ResolveScale() => EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling(SourceToClientScaling);

    /// <summary>編集の結果を通知して描画を更新する。</summary>
    /// <param name="change">変わった内容。</param>
    private void ApplyChange(TextEditChange change)
    {
        if ((change & TextEditChange.Text) != 0)
        {
            RaiseRichTextChanged();
            RestartCaretBlink();
        }

        if ((change & TextEditChange.Editing) != 0)
        {
            RaiseEditingChanged();
        }

        if (change != TextEditChange.None)
        {
            AfterSelectionChanged();
        }
    }

    /// <summary><see cref="RichTextChanged"/> を発生させる。</summary>
    private void RaiseRichTextChanged() => RichTextChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="EditingChanged"/> を発生させる。</summary>
    private void RaiseEditingChanged() => EditingChanged?.Invoke(this, EventArgs.Empty);

    /// <summary><see cref="SelectionChanged"/> を発生させる。</summary>
    private void RaiseSelectionChanged() => SelectionChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>本文が変わったかを返す（変わった内容を通知する）。</summary>
    /// <param name="change">変わった内容。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    private bool IsTextChanged(TextEditChange change)
    {
        ApplyChange(change);
        return (change & TextEditChange.Text) != 0;
    }

    /// <summary>選択範囲が変わったことを通知して描画を更新する。</summary>
    private void AfterSelectionChanged()
    {
        RaiseSelectionChanged();
        Redraw();

        // **ポップアップは選択に追随する**: 選択が無くなったら閉じ、位置が変わったら置き直す
        UpdateFormatBarHost();
    }

    /// <summary>位置（このコントロールの DIP）を元画像ピクセルへ写す。</summary>
    /// <param name="point">位置（DIP）。</param>
    /// <returns>位置（元画像ピクセル）。</returns>
    private EsPoint ToSource(Windows.Foundation.Point point)
    {
        var scale = ResolveScale();
        return new EsPoint(point.X / scale, point.Y / scale);
    }

    /// <summary>キャレットを点灯して描くかどうかを取得する。</summary>
    private bool IsCaretVisible => TextCaretBlink.IsVisible(DateTimeOffset.UtcNow - _caretBlinkStart);

    /// <summary>キャレットの点滅を点灯から始め直す。</summary>
    private void RestartCaretBlink()
    {
        _caretBlinkStart = DateTimeOffset.UtcNow;
        if (!_caretTimer.IsEnabled)
        {
            _caretTimer.Start();
        }
    }

    /// <summary>キーと IME の宛先が本コントロール（または入力の受け口）にあるかどうかを取得する。</summary>
    /// <value>本コントロールか受け口にフォーカスがある場合は <see langword="true"/>。</value>
    /// <remarks>
    /// <b>受け口も「本文へ入力できる状態」に含める</b>: 編集中のフォーカスは受け口が持つため、
    /// 本コントロールだけを見ると「フォーカスが外れた」と誤判定し、フォーカスを取り直して変換を止める。
    /// </remarks>
    public bool HasInputFocus
    {
        get
        {
            if (_imeSink is not { } sink || XamlRoot is null)
            {
                return ReferenceEquals(FocusManager.GetFocusedElement(XamlRoot), this);
            }

            var focused = FocusManager.GetFocusedElement(XamlRoot);
            return ReferenceEquals(focused, this) || ReferenceEquals(focused, sink);
        }
    }

    /// <summary>キーが押されたときの処理（割り当ては <see cref="TextEditKeyMap"/> が単一所有する）。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">キーの引数。</param>
    private void OnEditorKeyDown(object sender, KeyRoutedEventArgs e)
    {
        _ = sender;
        if (TryHandleEditingKey(e))
        {
            e.Handled = true;
        }
    }

    /// <summary>キーを本文の編集操作へ適用する（IME の受け口がフォーカスを持つ場合の転送口）。</summary>
    /// <param name="e">キーの引数。</param>
    /// <returns>処理した場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>割り当ては <see cref="TextEditKeyMap"/> が単一所有する</b>: 本コントロールと IME の受け口が
    /// 同じ規則で動くよう、キーの解釈を 2 か所に書かない。
    /// </remarks>
    internal bool TryHandleEditingKey(KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);

        if (!IsInputEnabled || !IsEditing)
        {
            return false;
        }

        var request = TextEditKeyMap.Resolve(ToTextEditKey(e.Key), CurrentModifiers());
        switch (request.Command)
        {
            case TextEditCommand.EndEdit:
                EndEdit();
                return true;
            case TextEditCommand.Copy:
                _ = TryCopyAsync();
                return true;
            case TextEditCommand.Cut:
                _ = TryCutAsync();
                return true;
            case TextEditCommand.Paste:
                _ = PasteAsync();
                return true;
        }

        var change = _editor.Execute(request, ResolveLineIndex);
        if (change == TextEditChange.None)
        {
            return false;
        }

        ApplyChange(change);
        return true;
    }

    /// <summary>フォーカスを受け取ったときに IME の受け口へ移す。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">引数。</param>
    /// <remarks>
    /// <b>編集中は受け口が入力の窓口になる</b>: 本コントロールがフォーカスを持つと IME の宛先が
    /// 無く、変換が始まらずローマ字が ASCII のまま本文へ入る（実測）。 ホストが本コントロールへ
    /// フォーカスを戻す経路（書式バー・再配置）でも、受け口へ移し直して変換を続けられるようにする。
    /// </remarks>
    private void OnEditorGotFocus(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (IsInputEnabled && IsEditing)
        {
            FocusImeSink();
        }
    }

    /// <summary>文字入力を処理する。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">入力の引数。</param>
    private void OnEditorCharacterReceived(UIElement sender, CharacterReceivedRoutedEventArgs e)
    {
        _ = sender;

        // **子（IME の受け口）から伝播した文字は扱わない**: CharacterReceived は伝播するため、
        // 受け口が受けた文字をここでも入れると同じ文字が 2 回入る（実測）。
        if (!ReferenceEquals(e.OriginalSource, this))
        {
            return;
        }

        if (!IsInputEnabled || !IsEditing)
        {
            return;
        }

        var character = e.Character;
        if (character < ' ')
        {
            return;
        }

        TryReplaceSelection(character.ToString());
        e.Handled = true;
    }

    /// <summary>ポインターが押されたときの処理（キャレットの移動・選択の開始）。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnEditorPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        if (!IsInputEnabled)
        {
            return;
        }

        // **押下で編集を始める**: 利用者は「編集を開始」を押さずに本文へ書き始められる
        BeginEdit();
        SetCaretFromPoint(
            ToSource(e.GetCurrentPoint(this).Position),
            (CurrentModifiers() & TextEditModifiers.Shift) != 0
                ? TextSelectionMode.Extend
                : TextSelectionMode.Move);

        // **フォーカスは IME の受け口へ残す**: 本コントロールがフォーカスを取ると IME の宛先が
        // 無くなり、変換が始まらない（ローマ字が ASCII のまま本文へ入る）。
        // キーは受け口の KeyDown から本文へ転送するため、フォーカスを本コントロールへ戻す必要はない。
        FocusImeSink();
        CapturePointer(e.Pointer);
        e.Handled = true;
    }

    /// <summary>ポインターが動いたときの処理（選択の拡張）。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnEditorPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        if (IsInputEnabled && IsEditing && e.Pointer.IsInContact)
        {
            SetCaretFromPoint(ToSource(e.GetCurrentPoint(this).Position), TextSelectionMode.Extend);
        }
    }

    /// <summary>ポインターが離されたときの処理。</summary>
    /// <param name="sender">送信元。</param>
    /// <param name="e">ポインターの引数。</param>
    private void OnEditorPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _ = sender;
        ReleasePointerCapture(e.Pointer);
    }

    /// <summary>押されている修飾キーを本層の修飾キーへ写す。</summary>
    /// <returns>本層の修飾キー。</returns>
    private static TextEditModifiers CurrentModifiers()
    {
        var result = TextEditModifiers.None;
        if (IsDown(VirtualKey.Control))
        {
            result |= TextEditModifiers.Control;
        }

        if (IsDown(VirtualKey.Shift))
        {
            result |= TextEditModifiers.Shift;
        }

        if (IsDown(VirtualKey.Menu))
        {
            result |= TextEditModifiers.Alt;
        }

        return result;
    }

    /// <summary>キーが押されているかどうかを取得する。</summary>
    /// <param name="key">キー。</param>
    /// <returns>押されている場合は <see langword="true"/>。</returns>
    private static bool IsDown(VirtualKey key)
        => (Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(key) & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;

    /// <summary>UI のキーを本層のキーへ写す（本層が扱うキーだけ）。</summary>
    /// <param name="key">UI のキー。</param>
    /// <returns>本層のキー。</returns>
    private static TextEditKey ToTextEditKey(VirtualKey key) => key switch
    {
        VirtualKey.A => TextEditKey.A,
        VirtualKey.B => TextEditKey.B,
        VirtualKey.C => TextEditKey.C,
        VirtualKey.I => TextEditKey.I,
        VirtualKey.U => TextEditKey.U,
        VirtualKey.V => TextEditKey.V,
        VirtualKey.X => TextEditKey.X,
        VirtualKey.Number5 or Numpad5 => TextEditKey.Digit5,
        VirtualKey.Escape => TextEditKey.Escape,
        VirtualKey.Enter => TextEditKey.Enter,
        VirtualKey.Back => TextEditKey.Back,
        VirtualKey.Delete => TextEditKey.Delete,
        VirtualKey.Left => TextEditKey.Left,
        VirtualKey.Right => TextEditKey.Right,
        VirtualKey.Up => TextEditKey.Up,
        VirtualKey.Down => TextEditKey.Down,
        VirtualKey.Home => TextEditKey.Home,
        VirtualKey.End => TextEditKey.End,
        _ => TextEditKey.None,
    };
}
