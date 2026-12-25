using System.Text;
using EsUtil.Feature.StyledText.Logging;
using EsUtil.Ui.WinForms.Interop.Native;
using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Native.Win;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using EsUtil.Ui.WinForms.StyledText.Internal;

namespace EsUtil.Ui.WinForms.StyledText;

/// <summary>本文を表示し、その場で編集するコントロール（表示と編集を 1 つの部品にまとめる）。</summary>
/// <remarks>
/// <b>表示と編集を分けない</b>: 入力欄を重ねる方法では、書式（run 単位の色・太字）が反映されず、
/// 書式バーを操作するたびにフォーカスと選択が外れる。 本コントロールは本文を自分で描き、キー入力のたびに
/// 本文を書き換える（書式はその場で反映される）。<br/>
/// <b>規則は機能アセンブリの Core が単一所有する</b>: 本文の値とキャレット・選択・書式の適用は <see cref="TextEditor"/>（状態は <see cref="TextEditState"/>）、
/// キーの割り当ては <see cref="TextEditKeyMap"/>、折り返しと行の配置は <see cref="TextLayout"/> が決める。
/// 本コントロールは GDI+ の描画・入力・クリップボードの配線だけを行う。<br/>
/// <b>座標は元画像ピクセル</b>である: <see cref="SourceToClientScaling"/> で画面の DIP へ写す。
/// </remarks>
public sealed class StyledTextControl : Control
{
    /// <summary>組み込みの書式バーを作るファクトリーを作る。</summary>
    /// <returns>組み込みのバーを返すファクトリー。</returns>
    public static IStyledTextFormatBarFactory CreateDefaultFormatBarFactory()
        => new StyledTextFormatBarFactory();

    /// <summary>選択した文字と貼り付ける文字列を読み書きする Windows のクリップボード。</summary>
    private static readonly WinClipboard s_clipboard = new();

    /// <summary>キャレットの点滅を進めるタイマー（編集中だけ動かす）。</summary>
    private readonly System.Windows.Forms.Timer _caretTimer = new() { Interval = TextCaretBlink.IntervalMilliseconds };

    /// <summary>本文の値と編集の状態（規則は機能アセンブリの Core が単一所有する）。</summary>
    private TextEditor _editor = new();

    /// <summary>ログの出力先（既定は何も出力しない）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ログの接頭辞（編集器へ設定する値）。</summary>
    private string? _logPrefix;

    /// <summary>キャレットの点滅を始めた時刻。</summary>
    private DateTimeOffset _caretBlinkStart = DateTimeOffset.UtcNow;

    /// <summary>ポインターで文字を選んでいる最中かどうか。</summary>
    private bool _isSelectingText;

    /// <summary>入力を受け付けるかどうか（既定は受け付ける）。</summary>
    private bool _isInputEnabled = true;

    /// <summary>本文の編集と表示を担うコントロールを初期化する。</summary>
    public StyledTextControl()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.Selectable
            | ControlStyles.UserPaint,
            true);
        TabStop = true;
        _caretTimer.Tick += (_, _) =>
        {
            if (IsEditing)
            {
                Invalidate();
            }
            else
            {
                _caretTimer.Stop();
            }
        };
    }

    /// <summary>表示する本文を取得または設定する。</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public RichText RichTextValue
    {
        get => _editor.Text;
        set
        {
            _editor.Text = value ?? RichText.Empty;
            Invalidate();
        }
    }

    /// <summary>画面の DIP への倍率を取得または設定する。</summary>
    /// <value>元画像ピクセルから画面の DIP への倍率。 0 以下・非有限は 1 として扱う。</value>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public double SourceToClientScaling { get; set; } = 1.0;

    /// <summary>行間の倍率を取得または設定する。</summary>
    /// <value>行間の倍率。 0 以下・非有限は 1 として扱う。</value>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public double LineHeightFactor { get; set; } = 1.0;

    /// <summary>文字列と書式から実寸を測る関数を取得または設定する。</summary>
    /// <value>既定は本コントロールの描画 API で測る関数。</value>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Func<string, TextStyle, EsSize> TextMeasurer { get; set; } = RichTextPainter.Measure;

    /// <summary>本文の値と編集の状態を取得または設定する。</summary>
    /// <value>既定は本コントロールが作った実体。 ホストが既に編集器を持っている場合はその実体を設定する。</value>
    /// <remarks>
    /// <b>編集器を 2 つ持たない</b>: ホスト（注釈の編集セッションなど）が本文と状態を持っている場合は、
    /// 同じ実体を設定する（別の実体を持つとキャレットと本文が食い違う）。 状態（<see cref="TextEditState"/>）は
    /// 本プロパティの実体が持つため、個別に設定しない。
    /// </remarks>
    /// <exception cref="ArgumentNullException">設定する値が <see langword="null"/> の場合。</exception>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
            Invalidate();
        }
    }

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると出力しない。</value>
    /// <remarks>定義はコアの <see cref="TextLogMessage"/> が単一所有する。 設定すると現在の設定値を 1 行記録する。</remarks>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
            Invalidate();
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
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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

    /// <summary>書式バーの構成（フォントの一覧・色のボタン・色の表記）を取得または設定する。</summary>
    /// <value>既定の構成。</value>
    /// <remarks>差し替えるとバーを作り直す（表示中なら新しい構成のバーへ差し替わる）。</remarks>
    /// <exception cref="ArgumentNullException"><see langword="null"/> を設定した場合。</exception>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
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
            if (IsInputEnabled)
            {
                Focus();
            }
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

    /// <summary>ポップアップで出す書式バーを閉じる（コントロールの破棄時）。</summary>
    private void CloseFormatBarHost()
    {
        _formatBarHost?.Close();
        _formatBarHost = null;
    }

    /// <summary>コントロールを破棄するときに、枠なしのウィンドウも閉じる。</summary>
    /// <param name="disposing">マネージド リソースを解放する場合は <see langword="true"/>。</param>
    /// <remarks><b>ウィンドウは別のトップ レベル</b>であるため、閉じないと画面に取り残される。</remarks>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            CloseFormatBarHost();
        }

        base.Dispose(disposing);
    }

    /// <summary>DPI が変わったら描き直す（文字とキャレットの実寸を合わせる）。</summary>
    /// <param name="deviceDpiOld">変更前の DPI。</param>
    /// <param name="deviceDpiNew">変更後の DPI。</param>
    /// <remarks>倍率は描画と入力のたびに <see cref="Control.DeviceDpi"/> から解決するため、描き直すだけで追随する。</remarks>
    protected override void RescaleConstantsForDpi(int deviceDpiOld, int deviceDpiNew)
    {
        base.RescaleConstantsForDpi(deviceDpiOld, deviceDpiNew);

        Invalidate();
        UpdateFormatBarHost();
    }

    /// <summary>選択範囲の矩形（このコントロールの座標。 物理ピクセル）を取得する。</summary>
    /// <value>選択範囲の外接矩形。 選択が無い・解決できない場合は <see cref="CaretRect"/>。</value>
    internal RectangleF SelectionBounds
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

            return new RectangleF(
                (float)(left * scale),
                (float)(top * scale),
                (float)((right - left) * scale),
                (float)((bottom - top) * scale));
        }
    }

    /// <summary>入力を受け付けるかどうかを取得または設定する。</summary>
    /// <value>入力を受け付ける場合は <see langword="true"/>（既定）。 表示専用にする場合は <see langword="false"/>。</value>
    /// <remarks>
    /// <b>ホストが入力を所有する場合に使う</b>: 注釈のレイヤーのように入力とフォーカスを自分で持つホストへ
    /// 重ねるとき、本コントロールがフォーカスを奪うとキーと IME の宛先が変わってしまう。 表示専用にすると
    /// フォーカスも入力も取らない（描画だけを行う）。
    /// </remarks>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsInputEnabled
    {
        get => _isInputEnabled;
        set
        {
            if (_isInputEnabled == value)
            {
                return;
            }

            _isInputEnabled = value;
            SetStyle(ControlStyles.Selectable, value);
            TabStop = value;
            if (!value && _editor.IsEditing)
            {
                _caretTimer.Stop();
                _editor.EndEdit();
                ApplyChange(TextEditChange.Editing | TextEditChange.Selection);
            }
            Invalidate();
        }
    }

    /// <summary>キーと IME の宛先が本コントロールにあるかどうかを取得する。</summary>
    /// <value>本コントロールにフォーカスがある場合は <see langword="true"/>。</value>
    /// <remarks>
    /// 編集中のフォーカスが別の要素（WinUI 3 版の IME の受け口など）へ移る UI でも、
    /// ホストが同じ判断（フォーカスを戻すかどうか）に使える入口である。
    /// </remarks>
    public bool HasInputFocus => Focused;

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
        if (!_isInputEnabled)
        {
            return;
        }

        if (_editor.BeginEdit() == TextEditChange.None)
        {
            Focus();
            return;
        }

        Focus();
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
    public bool TryReplaceSelection(string text)
        => _isInputEnabled && IsTextChanged(_editor.ReplaceSelection(text));

    /// <summary>指定した範囲を文字列で置き換える。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="end">終了位置（文字数）。</param>
    /// <param name="text">置き換える文字列（空なら削除）。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryReplaceRange(int start, int end, string text)
        => _isInputEnabled && IsTextChanged(_editor.ReplaceRange(start, end, text));

    /// <summary>選択範囲、またはキャレットの前後の 1 クラスタを削除する。</summary>
    /// <param name="direction">キャレットの前方または後方を削除する方向。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryDeleteAtCaret(TextDeleteDirection direction)
        => _isInputEnabled && IsTextChanged(_editor.DeleteAtCaret(direction));

    /// <summary>選択範囲の書式を丸ごと適用する（選択が無ければ以降の入力へ回す）。</summary>
    /// <param name="style">適用する書式。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryApplyStyle(TextStyle style)
        => _isInputEnabled && IsTextChanged(_editor.ApplyStyle(style));

    /// <summary>指定した範囲の書式を丸ごと適用する。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 以下は本文全体）。</param>
    /// <param name="style">適用する書式。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryApplyStyle(int start, int length, TextStyle style)
        => _isInputEnabled && IsTextChanged(_editor.ApplyStyle(start, length, style));

    /// <summary>選択範囲の書式を 1 属性だけ変換する（選択が無ければ以降の入力へ回す）。</summary>
    /// <param name="transform">現在の書式を受け取って新しい書式を返す関数。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryTransformStyle(Func<TextStyle, TextStyle> transform)
        => _isInputEnabled && IsTextChanged(_editor.TransformStyle(transform));

    /// <summary>指定した範囲の書式を 1 属性だけ変換する。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 以下は本文全体）。</param>
    /// <param name="transform">現在の書式を受け取って新しい書式を返す関数。</param>
    /// <returns>本文を変えた場合は <see langword="true"/>。</returns>
    public bool TryTransformStyle(int start, int length, Func<TextStyle, TextStyle> transform)
        => _isInputEnabled && IsTextChanged(_editor.TransformStyle(start, length, transform));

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
            selectedText => Task.FromResult(s_clipboard.TryWriteText(selectedText))).ConfigureAwait(true);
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
        if (!_isInputEnabled)
        {
            return false;
        }

        var text = GetSelectedText();
        if (text.Length == 0)
        {
            return false;
        }

        var caret = CaretIndex;
        var selectionStart = SelectionStart;
        var selectionLength = SelectionLength;
        var cut = await _editor.TryCutAsync(
            selectedText => Task.FromResult(s_clipboard.TryWriteText(selectedText))).ConfigureAwait(true);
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
        if (!_isInputEnabled)
        {
            return Task.FromResult<string?>(null);
        }

        if (!s_clipboard.TryReadText(out var read) || read is null)
        {
            return Task.FromResult<string?>(null);
        }

        var caret = CaretIndex;
        var selectionStart = SelectionStart;
        var selectionLength = SelectionLength;
        var normalized = EsUtil.Feature.StyledText.TextInput.Normalize(read);
        TryReplaceSelection(normalized);
        _log.LogTextOperation("貼り付け", caret, selectionStart, selectionLength, normalized, prefix: _logPrefix);
        return Task.FromResult<string?>(normalized);
    }

    /// <summary>キャレットの矩形（このコントロールの座標。 物理ピクセル）を取得する。</summary>
    internal RectangleF CaretRect
    {
        get
        {
            if (_editor.ResolveCaretRect(ResolveBodySize(), TextMeasurer, LineHeightFactor) is not { } caret)
            {
                return default;
            }

            var scale = ResolveScale();
            return new RectangleF(
                (float)(caret.X * scale),
                (float)(caret.Y * scale),
                (float)TextEditorAppearance.CaretThicknessDip * (float)EsUtil.Platform.Core.Coord.DpiScaler.ToScaling(DeviceDpi),
                (float)(caret.Height * scale));
        }
    }

    /// <summary>キャレットの点滅を点灯から始め直す（ホストが入力を持つ場合に呼ぶ）。</summary>
    public void RefreshCaretBlink()
    {
        if (IsEditing)
        {
            RestartCaretBlink();
            Invalidate();
        }
    }

    /// <summary>画像の表示倍率を掛けたうえで本文・選択範囲・キャレットを描く。</summary>
    /// <param name="e">描画の引数。</param>
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var graphics = e.Graphics;
        graphics.Clear(BackColor);
        var scale = ResolveScale();
        var state = graphics.Save();
        try
        {
            graphics.ScaleTransform((float)scale, (float)scale);

            // **変換中の文字列も本文として描く**（重ねて描くと既存の文字と二重になる）
            var lines = ResolveLines();
            foreach (var line in lines)
            {
                RichTextPainter.DrawLine(graphics, line);
            }

            if (!IsEditing || TextLineIndex.Create(lines, DisplayText.PlainText) is not { } index)
            {
                return;
            }

            var selectionColor = TextEditorAppearance.SelectionColor;
            var selectionBrush = EsUtil.Ui.WinForms.Interop.Imaging.GdiFill.GetBrush(
                Color.FromArgb(selectionColor.A, selectionColor.R, selectionColor.G, selectionColor.B));
            foreach (var rect in index.ResolveSelectionRects(SelectionStart, SelectionEnd, TextMeasurer))
            {
                graphics.FillRectangle(
                    selectionBrush,
                    (float)rect.X,
                    (float)rect.Y,
                    (float)rect.Width,
                    (float)rect.Height);
            }

            // **変換中はキャレットを変換中の文字列の末尾へ置く**
            if (index.ResolveCaret(_editor.DisplayCaretIndex, TextMeasurer) is not { } caret || !IsCaretVisible)
            {
                return;
            }

            var color = TextEditorAppearance.CaretColor;
            var caretBrush = EsUtil.Ui.WinForms.Interop.Imaging.GdiFill.GetBrush(
                Color.FromArgb(color.A, color.R, color.G, color.B));

            // **キャレットの太さは DIP で一定**にする: この座標系は元画像ピクセルなので、DPI を掛けてから
            // 表示倍率だけで割る（描画面へ掛ける拡大は表示倍率 × DPI のため）
            var thickness = TextEditorAppearance.CaretThicknessDip
                / EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling(SourceToClientScaling);
            graphics.FillRectangle(
                caretBrush, (float)caret.X, (float)caret.Y, (float)thickness, (float)caret.Height);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    /// <summary>キーが押されたときの処理（割り当ては <see cref="TextEditKeyMap"/> が単一所有する）。</summary>
    /// <param name="e">キーの引数。</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (TryHandleEditingKey(e.KeyData))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    /// <summary>キーを本文の編集操作へ適用する（ホストの別要素がフォーカスを持つ場合の転送口）。</summary>
    /// <param name="keyData">キーと修飾キー（<see cref="Keys"/> の組み合わせ）。</param>
    /// <returns>処理した場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>割り当ては <see cref="TextEditKeyMap"/> が単一所有する</b>: 本コントロールとホストの
    /// 書式バーが同じ規則で動くよう、キーの解釈を 2 か所に書かない。
    /// </remarks>
    internal bool TryHandleEditingKey(Keys keyData)
    {
        if (!_isInputEnabled || !IsEditing)
        {
            return false;
        }

        var request = TextEditKeyMap.Resolve(ToTextEditKey(keyData & Keys.KeyCode), ToTextEditModifiers(keyData));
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

    /// <summary>キャレットを動かすキーをダイアログ キーではなく本文への入力として扱う。</summary>
    /// <param name="keyData">キーと修飾キー。</param>
    /// <returns>本文への入力として扱う場合は <see langword="true"/>。</returns>
    /// <remarks>
    /// <b>上書きが要る</b>: WinForms は矢印キー・Home・End をダイアログ キーとして扱うため、
    /// 上書きしないと押した時点でフォーカスが隣のコントロールへ移り、以降の文字入力が本文へ届かない
    /// （実測）。 編集中だけ本文のキーとして受け取る（編集していないときはフォーカス移動）。
    /// </remarks>
    protected override bool IsInputKey(Keys keyData)
    {
        if (_isInputEnabled && IsEditing)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Left:
                case Keys.Right:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                    return true;
            }
        }

        return base.IsInputKey(keyData);
    }

    /// <summary>文字入力を処理する。</summary>
    /// <param name="e">入力の引数。</param>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);

        if (!_isInputEnabled || !IsEditing || char.IsControl(e.KeyChar))
        {
            return;
        }

        TryReplaceSelection(e.KeyChar.ToString());
        e.Handled = true;
    }

    /// <summary>ポインターが押されたときの処理（キャレットの移動・選択の開始）。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);

        if (!_isInputEnabled || e.Button != MouseButtons.Left)
        {
            return;
        }

        // **押下で編集を始める**: 利用者は「編集を開始」を押さずに本文へ書き始められる
        BeginEdit();
        Focus();
        var extend = (ModifierKeys & Keys.Shift) != 0;
        SetCaretFromPoint(
            ToSource(e.Location),
            extend ? TextSelectionMode.Extend : TextSelectionMode.Move);
        _isSelectingText = true;
        Capture = true;
    }

    /// <summary>ポインターが動いたときの処理（選択の拡張）。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_isSelectingText)
        {
            SetCaretFromPoint(ToSource(e.Location), TextSelectionMode.Extend);
        }
    }

    /// <summary>ポインターが離されたときの処理（選択の終了）。</summary>
    /// <param name="e">ポインターの引数。</param>
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);

        if (_isSelectingText)
        {
            _isSelectingText = false;
            Capture = false;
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
        return new EsSize(Width / scale, Height / scale);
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

    /// <summary>表示倍率を取得する（元画像ピクセル → クライアント画素。 DPI を含む）。</summary>
    /// <returns>倍率。</returns>
    /// <remarks>
    /// <b>DPI を含める</b>: GDI+ の座標は物理ピクセルであるため、含めないと高 DPI で文字とキャレットが
    /// 小さくなる（ほかの UI 版は DIP で描くため、実寸が揃わない）。<br/>
    /// 正規化の規則は <see cref="EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling"/> が単一所有する。
    /// </remarks>
    private double ResolveScale()
        => EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling(
            EsUtil.Platform.Core.Coord.DpiScaler.NormalizeScaling(SourceToClientScaling)
            * EsUtil.Platform.Core.Coord.DpiScaler.ToScaling(DeviceDpi));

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
        Invalidate();

        // **ポップアップは選択に追随する**: 選択が無くなったら閉じ、位置が変わったら置き直す
        UpdateFormatBarHost();
    }

    /// <summary>位置（このコントロールの DIP）を元画像ピクセルへ写す。</summary>
    /// <param name="point">位置（DIP）。</param>
    /// <returns>位置（元画像ピクセル）。</returns>
    private EsPoint ToSource(Point point)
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
        if (!_caretTimer.Enabled)
        {
            _caretTimer.Start();
        }
    }

    /// <summary>UI の修飾キーを本層の修飾キーへ写す。</summary>
    /// <param name="keyData">キーと修飾キー（<see cref="Keys"/> の組み合わせ）。</param>
    /// <returns>本層の修飾キー。</returns>
    private static TextEditModifiers ToTextEditModifiers(Keys keyData)
    {
        var result = TextEditModifiers.None;
        if ((keyData & Keys.Control) != 0)
        {
            result |= TextEditModifiers.Control;
        }

        if ((keyData & Keys.Shift) != 0)
        {
            result |= TextEditModifiers.Shift;
        }

        if ((keyData & Keys.Alt) != 0)
        {
            result |= TextEditModifiers.Alt;
        }

        return result;
    }

    /// <summary>UI のキーを本層のキーへ写す（本層が扱うキーだけ）。</summary>
    /// <param name="key">UI のキー。</param>
    /// <returns>本層のキー。</returns>
    private static TextEditKey ToTextEditKey(Keys key) => key switch
    {
        Keys.A => TextEditKey.A,
        Keys.B => TextEditKey.B,
        Keys.C => TextEditKey.C,
        Keys.I => TextEditKey.I,
        Keys.U => TextEditKey.U,
        Keys.V => TextEditKey.V,
        Keys.X => TextEditKey.X,
        Keys.D5 or Keys.NumPad5 => TextEditKey.Digit5,
        Keys.Escape => TextEditKey.Escape,
        Keys.Enter => TextEditKey.Enter,
        Keys.Back => TextEditKey.Back,
        Keys.Delete => TextEditKey.Delete,
        Keys.Left => TextEditKey.Left,
        Keys.Right => TextEditKey.Right,
        Keys.Up => TextEditKey.Up,
        Keys.Down => TextEditKey.Down,
        Keys.Home => TextEditKey.Home,
        Keys.End => TextEditKey.End,
        _ => TextEditKey.None,
    };

    /// <summary>IME の変換内容をウィンドウ メッセージから受け取る。</summary>
    /// <param name="m">メッセージ。</param>
    /// <remarks>
    /// <b>変換中の文字列は本文へ入れない</b>: 表示にだけ入れ、確定した文字列だけを本文へ入れる
    /// （変換を取り消しても本文が変わらない）。 入力欄を重ねないため、変換の窓口は本コントロールが持つ。
    /// </remarks>
    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case ImeInterop.WmImeStartComposition:
                SetPreedit(string.Empty);
                break;
            case ImeInterop.WmImeEndComposition:
                SetPreedit(string.Empty);
                break;
            case ImeInterop.WmImeComposition:
                HandleImeComposition((int)m.LParam);
                break;
            case ImeInterop.WmImeChar when _pendingImeChars > 0:
                // **確定した文字列は 2 度届く**: WM_IME_COMPOSITION（GCS_RESULTSTR）で本文へ入れているため、
                // 同じ文字を運ぶ WM_IME_CHAR は捨てる（捨てないと 1 文字確定するたびに 2 文字入る）。
                _pendingImeChars--;
                return;
            default:
                break;
        }

        base.WndProc(ref m);
    }

    /// <summary>WM_IME_COMPOSITION で本文へ入れた文字数（続いて届く WM_IME_CHAR を捨てるために数える）。</summary>
    private int _pendingImeChars;

    /// <summary>IME の変換内容を本文へ反映する。</summary>
    /// <param name="flags">変換の指定（<c>GCS_*</c> の組み合わせ）。</param>
    private void HandleImeComposition(int flags)
    {
        if (!_isInputEnabled || !IsEditing)
        {
            return;
        }

        if ((flags & ImeInterop.GcsResultStr) != 0)
        {
            var committed = ReadCompositionString(ImeInterop.GcsResultStr);
            SetPreedit(string.Empty);
            if (committed.Length > 0)
            {
                TryReplaceSelection(committed);
                _pendingImeChars = committed.Length;
                PositionCompositionWindow();
                return;
            }
        }

        if ((flags & ImeInterop.GcsCompStr) != 0)
        {
            SetPreedit(ReadCompositionString(ImeInterop.GcsCompStr));
            PositionCompositionWindow();
        }
    }

    /// <summary>変換候補のウィンドウをキャレットの位置へ置く。</summary>
    /// <remarks>
    /// <b>位置を指定しないと候補が画面の隅に出る</b>: 入力欄を重ねないため、キャレットの位置を IME へ
    /// 伝えるのは本コントロールの責務である（変換中の文字の末尾へ出す）。
    /// </remarks>
    private void PositionCompositionWindow()
    {
        var context = ImeInterop.GetContext(Handle);
        if (context == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var caret = CaretRect;
            var form = new ImeInterop.CompositionForm
            {
                Style = ImeInterop.CfsPoint,
                CurrentPosition = new ImeInterop.NativePoint
                {
                    X = (int)Math.Round(caret.X),
                    Y = (int)Math.Round(caret.Bottom),
                },
            };

            _ = ImeInterop.SetCompositionWindow(context, ref form);
        }
        finally
        {
            _ = ImeInterop.ReleaseContext(Handle, context);
        }
    }

    /// <summary>IME の変換文字列を読み取る。</summary>
    /// <param name="kind">読み取る種類（<c>GCS_COMPSTR</c> / <c>GCS_RESULTSTR</c>）。</param>
    /// <returns>読み取った文字列（取得できない場合は空）。</returns>
    private string ReadCompositionString(int kind)
    {
        var context = ImeInterop.GetContext(Handle);
        if (context == IntPtr.Zero)
        {
            return string.Empty;
        }

        try
        {
            var size = ImeInterop.GetCompositionString(context, kind, null, 0);
            if (size <= 0)
            {
                return string.Empty;
            }

            var buffer = new byte[size];
            var read = ImeInterop.GetCompositionString(context, kind, buffer, size);
            return read <= 0 ? string.Empty : Encoding.Unicode.GetString(buffer, 0, read);
        }
        finally
        {
            _ = ImeInterop.ReleaseContext(Handle, context);
        }
    }

    /// <summary>IME の変換中の文字列を設定する（本文へは入れない）。</summary>
    /// <param name="value">変換中の文字列。</param>
    private void SetPreedit(string value) => PreeditText = value;
}
