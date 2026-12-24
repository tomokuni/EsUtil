using EsUtil.Feature.StyledText.Logging;
using EsUtil.Platform.Core.Geometry;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.StyledText;

/// <summary>編集中の本文（値・キャレット・選択・書式・変換中の文字列）の状態と操作（単一所有）。</summary>
/// <remarks>
/// <b>編集の規則はコア（本アセンブリ）が単一所有する</b>: キャレット・選択・書式の適用は <see cref="TextEditState"/>、キーの割り当ては
/// <see cref="TextEditKeyMap"/>、折り返しと行の配置は <see cref="TextLayout"/> が決める。 本クラスは「どの本文を編集しているか」を
/// 1 か所に持ち、UI が同じ順序で同じ結果を得るための入口になる。<br/>
/// <b>UI は本クラスを操作し、描画と通知だけを行う</b>: 値・状態の写しを UI ごとに持たない（写しは片方だけ直したときに食い違う）。<br/>
/// <b>本文は不変</b>である: 編集は新しい <see cref="RichText"/> を <see cref="Text"/> へ書き戻し、変化が無ければ何もしない。<br/>
/// <b>クリップボードとキーの受理は UI が持つ</b>: 本クラスは要求（<see cref="TextEditCommand"/>）のうち本文の操作だけを実行する。
/// </remarks>
public sealed class TextEditor
{
    /// <summary>編集している本文（キャレットと選択の範囲は本値の文字数で数える）。</summary>
    private RichText _text = RichText.Empty;

    /// <summary>キャレット・選択・書式の状態。</summary>
    private TextEditState _state = new();

    /// <summary>IME の変換中の文字列（本文へは入れない）。</summary>
    private string _preeditText = string.Empty;

    /// <summary>ログの出力先（既定は何も出力しない）。</summary>
    private ILogger _log = NullLogger.Instance;

    /// <summary>ホストが設定した接頭辞（未設定は null）。</summary>
    private string? _logPrefix;

    /// <summary>本文・選択・編集状態の変更世代（切り取りの待機中に変化したかを判定する）。</summary>
    private long _revision;

    /// <summary>直前に解決した折り返しの本文。</summary>
    private RichText? _layoutText;

    /// <summary>直前に解決した本文領域。</summary>
    private EsSize _layoutBodySize;

    /// <summary>直前に解決した行間係数。</summary>
    private double _layoutLineHeightFactor;

    /// <summary>直前に解決した文字の実寸測定関数。</summary>
    private Func<string, TextStyle, EsSize>? _layoutMeasureText;

    /// <summary>直前に解決した行の並び。</summary>
    private IReadOnlyList<TextLinePlan>? _layoutLines;

    /// <summary>直前に解決した変換中の描画本文。</summary>
    private RichText? _displayTextCache;

    /// <summary>変換中の描画本文を解決した元の本文。</summary>
    private RichText? _displayTextCacheSource;

    /// <summary>変換中の描画本文を解決したキャレット位置。</summary>
    private int _displayTextCacheCaret = -1;

    /// <summary>変換中の描画本文を解決した変換文字列。</summary>
    private string? _displayTextCachePreedit;

    /// <summary>直前に解決した行と文字位置の対応。</summary>
    private TextLineIndex? _layoutLineIndex;

    /// <summary>行と文字位置の対応を解決した行の並び。</summary>
    private IReadOnlyList<TextLinePlan>? _layoutLineIndexLines;

    /// <summary>行と文字位置の対応を解決した本文の文字列。</summary>
    private string? _layoutLineIndexText;

    /// <summary>編集している本文を取得または設定する。</summary>
    /// <value>表示・編集する本文。 設定すると編集位置を本文の範囲へ収める。</value>
    /// <exception cref="ArgumentNullException">設定する値が <see langword="null"/> の場合。</exception>
    public RichText Text
    {
        get => _text;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            _text = value;
            AdvanceRevision();
            if (_state.IsActive)
            {
                _state.Clamp(_text.PlainText.Length);
            }
        }
    }

    /// <summary>キャレット・選択・書式の状態を取得または設定する。</summary>
    /// <value>既定は本クラスが作った状態。 ホストが既に状態を持っている場合はその実体を設定する。</value>
    /// <remarks><b>状態を 2 つ持たない</b>: ホストと共有する場合は同じ実体を設定する（別の状態を持つとキャレットと本文が食い違う）。</remarks>
    public TextEditState EditState
    {
        get => _state;
        set
        {
            _state = value ?? new TextEditState();
            AdvanceRevision();
        }
    }

    /// <summary>IME の変換中の文字列を取得または設定する（本文へは入れない）。</summary>
    /// <value>変換中の文字列。 空なら変換していない。</value>
    public string PreeditText
    {
        get => _preeditText;
        set
        {
            var next = value ?? string.Empty;
            if (string.Equals(_preeditText, next, StringComparison.Ordinal))
            {
                return;
            }

            _preeditText = next;
            AdvanceRevision();
        }
    }

    /// <summary>ログの出力先を取得または設定する。</summary>
    /// <value>ロガー。 null を設定すると出力しない。</value>
    /// <remarks>編集操作の記録（本文の変更・書式の適用・選択）は <see cref="TextLogMessage"/> が単一所有する。</remarks>
    public ILogger Logger
    {
        get => _log;
        set => _log = value ?? NullLogger.Instance;
    }

    /// <summary>ログの接頭辞を取得または設定する。</summary>
    /// <value>接頭辞（例: <c>[StyledText]</c>）。 null または空白を設定すると既定値へ戻す。</value>
    public string? LogPrefix
    {
        get => _logPrefix;
        set
        {
            _logPrefix = value;
        }
    }

    /// <summary>本文を編集中かどうかを取得する。</summary>
    public bool IsEditing => _state.IsActive;

    /// <summary>キャレットの位置（文字数）を取得する。</summary>
    public int CaretIndex => _state.CaretIndex;

    /// <summary>選択範囲の開始位置（文字数）を取得する。</summary>
    public int SelectionStart => _state.SelectionStart;

    /// <summary>選択範囲の終了位置（文字数）を取得する。</summary>
    public int SelectionEnd => _state.SelectionEnd;

    /// <summary>選択範囲の長さ（文字数）を取得する。</summary>
    public int SelectionLength => _state.SelectionLength;

    /// <summary>本文の文字を選んでいるかどうかを取得する。</summary>
    public bool HasSelection => _state.HasSelection;

    /// <summary>書式バーへ表示する書式を取得する（選択が無い間は覚えた書式）。</summary>
    public TextStyle SelectedTextStyle => _state.ResolveDisplayStyle(_text);

    /// <summary>描画に使う本文を取得する（変換中の文字列を含む）。</summary>
    /// <value>変換中でなければ <see cref="Text"/>。 変換中は変換中の文字列を入れた描画用の値。</value>
    public RichText DisplayText
    {
        get
        {
            if (string.IsNullOrEmpty(_preeditText))
            {
                return _text;
            }

            if (ReferenceEquals(_displayTextCacheSource, _text)
                && _displayTextCacheCaret == _state.CaretIndex
                && string.Equals(_displayTextCachePreedit, _preeditText, StringComparison.Ordinal)
                && _displayTextCache is not null)
            {
                return _displayTextCache;
            }

            var display = TextCompositionPreview.Apply(_text, _state.CaretIndex, _preeditText);
            _displayTextCacheSource = _text;
            _displayTextCacheCaret = _state.CaretIndex;
            _displayTextCachePreedit = _preeditText;
            _displayTextCache = display;
            return display;
        }
    }

    /// <summary>描画に使うキャレットの位置を取得する（変換中の文字列の分だけ進む）。</summary>
    public int DisplayCaretIndex => TextCompositionPreview.ResolveCaret(_state.CaretIndex, _preeditText);

    /// <summary>本文の編集を始める（キャレットを本文の末尾へ置く）。</summary>
    /// <returns>変わった内容。 既に編集中の場合は <see cref="TextEditChange.None"/>。</returns>
    public TextEditChange BeginEdit()
    {
        if (_state.IsActive)
        {
            return TextEditChange.None;
        }

        _state.BeginEdit(_text.PlainText.Length);
        _preeditText = string.Empty;
        AdvanceRevision();
        _log.LogEditingStarted(_state.CaretIndex, _text.PlainText, prefix: _logPrefix);
        return TextEditChange.Editing | TextEditChange.Selection;
    }

    /// <summary>本文の編集を終える（内容は既に <see cref="Text"/> へ入っている）。</summary>
    /// <returns>変わった内容。 編集中でない場合は <see cref="TextEditChange.None"/>。</returns>
    public TextEditChange EndEdit()
    {
        if (!_state.IsActive)
        {
            return TextEditChange.None;
        }

        _state.EndEdit();
        _preeditText = string.Empty;
        AdvanceRevision();
        _log.LogEditingEnded(_state.CaretIndex, _state.SelectionStart, _state.SelectionLength, prefix: _logPrefix);
        return TextEditChange.Editing | TextEditChange.Selection;
    }

    /// <summary>選択範囲を指定する（端は書記素クラスタの境界へ揃える）。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 は選択なし）。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange Select(int start, int length)
    {
        _state.Select(_text, start, length);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>本文全体を選択する。</summary>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange SelectAll()
    {
        _state.SelectAll(_text);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>選択範囲を指定する（IME が持つ選択位置を写す場合）。</summary>
    /// <param name="start">開始位置（文字数）。 範囲外は本文の範囲へ丸める。</param>
    /// <param name="end">終了位置（文字数）。 範囲外は本文の範囲へ丸める。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange SelectRange(int start, int end)
    {
        var length = _text.PlainText.Length;
        var from = Math.Clamp(start, 0, length);
        var to = Math.Clamp(end, from, length);
        _state.Select(_text, from, to - from);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>キャレットを指定位置へ移す（書記素クラスタの境界へ揃える）。</summary>
    /// <param name="index">移動先（文字数）。 範囲外は本文の範囲へ丸める。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange MoveCaret(int index, TextSelectionMode selectionMode)
    {
        _state.MoveToCluster(_text, index, selectionMode);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>キャレットを前後の 1 クラスタへ移す（選択があるときは選択の端へ畳む）。</summary>
    /// <param name="direction">移動する向き（負は左、正は右）。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange MoveCaretByCluster(int direction, TextSelectionMode selectionMode)
        => MoveCaret(_state.ResolveClusterTarget(direction, selectionMode), selectionMode);

    /// <summary>キャレットを上下の行の同じ桁へ移す。</summary>
    /// <param name="lines">本文の行（無い場合は移動しない）。</param>
    /// <param name="delta">移動する行数。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange MoveCaretByLine(TextLineIndex? lines, int delta, TextSelectionMode selectionMode)
    {
        _state.TryMoveByLine(lines, _text.PlainText.Length, delta, selectionMode);
        _state.SnapCaretToCluster(_text, selectionMode);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>キャレットを行の先頭・末尾へ移す。</summary>
    /// <param name="lines">本文の行（無い場合は本文の先頭・末尾へ移す）。</param>
    /// <param name="edge">行の先頭または末尾。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange MoveCaretToLineEdge(TextLineIndex? lines, TextLineEdge edge, TextSelectionMode selectionMode)
    {
        _state.MoveToLineEdge(lines, _text.PlainText.Length, edge, selectionMode);
        _state.SnapCaretToCluster(_text, selectionMode);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>位置（元画像ピクセル）に最も近い文字位置へキャレットを移す。</summary>
    /// <param name="lines">本文の行。</param>
    /// <param name="point">位置（元画像ピクセル）。</param>
    /// <param name="selectionMode">キャレット移動後の選択範囲の扱い。</param>
    /// <param name="measureText">文字列と書式から実寸を測る関数。</param>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="lines"/> または <paramref name="measureText"/> が null の場合。</exception>
    public TextEditChange SetCaretFromPoint(
        TextLineIndex lines, EsPoint point, TextSelectionMode selectionMode, Func<string, TextStyle, EsSize> measureText)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(measureText);

        _state.SetCaretFromPoint(lines, point, _text.PlainText.Length, selectionMode, measureText);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>キャレットと選択の起点を本文の範囲へ収める（履歴から戻したときなど）。</summary>
    /// <returns>変わった内容（常に <see cref="TextEditChange.Selection"/>）。</returns>
    public TextEditChange ClampCaret()
    {
        _state.Clamp(_text.PlainText.Length);
        _state.SnapCaretToCluster(_text, TextSelectionMode.Extend);
        LogSelection();
        return TextEditChange.Selection;
    }

    /// <summary>選択範囲を文字列で置き換える（選択が無ければ挿入）。</summary>
    /// <param name="inserted">挿入する文字列（空なら削除。 改行は <c>\n</c> へ揃える）。</param>
    /// <returns>変わった内容。 本文が変わらない場合は <see cref="TextEditChange.Selection"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inserted"/> が null の場合。</exception>
    /// <remarks><b>改行の正規化は本メソッドが行う</b>（入力・IME・貼り付けのどの経路からも同じ本文になる）。</remarks>
    public TextEditChange ReplaceSelection(string inserted)
    {
        ArgumentNullException.ThrowIfNull(inserted);
        return CommitText(_state.ReplaceSelection(_text, TextInput.Normalize(inserted)));
    }

    /// <summary>指定した範囲を文字列で置き換える（ホストが範囲を指定する場合）。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="end">終了位置（文字数）。</param>
    /// <param name="inserted">置き換える文字列（空なら削除。 改行は <c>\n</c> へ揃える）。</param>
    /// <returns>変わった内容。 本文が変わらない場合は <see cref="TextEditChange.Selection"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inserted"/> が null の場合。</exception>
    public TextEditChange ReplaceRange(int start, int end, string inserted)
    {
        ArgumentNullException.ThrowIfNull(inserted);
        return CommitText(_state.ReplaceRange(_text, start, end, TextInput.Normalize(inserted)));
    }

    /// <summary>選択範囲、またはキャレットの前後の 1 クラスタを削除する。</summary>
    /// <param name="direction">キャレットの前方または後方を削除する方向。</param>
    /// <returns>変わった内容。 本文が変わらない場合は <see cref="TextEditChange.Selection"/>。</returns>
    public TextEditChange DeleteAtCaret(TextDeleteDirection direction)
        => CommitText(_state.Delete(_text, direction));

    /// <summary>選択範囲の書式を丸ごと適用する（選択が無ければ以降の入力へ回す）。</summary>
    /// <param name="style">適用する書式。</param>
    /// <returns>変わった内容。 本文が変わらない場合は <see cref="TextEditChange.Selection"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="style"/> が null の場合。</exception>
    public TextEditChange ApplyStyle(TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);

        var change = Commit(_state.ApplyStyle(_text, style));
        LogStyleApplied(SelectionStart, SelectionLength, change);
        return change;
    }

    /// <summary>指定した範囲の書式を丸ごと適用する（ホストが範囲を指定する場合）。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 以下は本文全体）。</param>
    /// <param name="style">適用する書式。</param>
    /// <returns>変わった内容。 適用する範囲が無い場合は <see cref="TextEditChange.None"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="style"/> が null の場合。</exception>
    public TextEditChange ApplyStyle(int start, int length, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);

        _state.SetTypingStyle(style);
        if (TextStyleEdit.ResolveRange(start, length) is not { } range)
        {
            return TextEditChange.None;
        }

        var change = Commit(_text.ApplyStyle(range.Start, range.Length, style));
        LogStyleApplied(range.Start, range.Length, change);
        return change;
    }

    /// <summary>選択範囲の書式を 1 属性だけ変換する（選択が無ければ以降の入力へ回す）。</summary>
    /// <param name="transform">現在の書式を受け取って新しい書式を返す関数（範囲には 1 度だけ適用する）。</param>
    /// <returns>変わった内容。 本文が変わらない場合は <see cref="TextEditChange.Selection"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合。</exception>
    public TextEditChange TransformStyle(Func<TextStyle, TextStyle> transform)
    {
        var change = Commit(_state.TransformStyle(_text, transform));
        LogStyleApplied(SelectionStart, SelectionLength, change);
        return change;
    }

    /// <summary>指定した範囲の書式を 1 属性だけ変換する（ホストが範囲を指定する場合）。</summary>
    /// <param name="start">開始位置（文字数）。</param>
    /// <param name="length">長さ（文字数。 0 以下は本文全体）。</param>
    /// <param name="transform">現在の書式を受け取って新しい書式を返す関数。</param>
    /// <returns>変わった内容。 本文が変わらない場合は <see cref="TextEditChange.Selection"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合。</exception>
    /// <remarks>
    /// <b>変えない属性は run ごとの値を保つ</b>: 変換で変わった属性だけを範囲の各 run へ重ねる
    /// （変換後の書式をそのまま書くと、範囲内の色・太字・大きさが基準の値へ揃ってしまう）。
    /// </remarks>
    public TextEditChange TransformStyle(int start, int length, Func<TextStyle, TextStyle> transform)
    {
        ArgumentNullException.ThrowIfNull(transform);

        var at = Math.Clamp(start, 0, _text.PlainText.Length);
        var basis = _text.StyleAt(at);
        var next = transform(basis);
        _state.SetTypingStyle(next);
        var change = Commit(_text.TransformStyle(start, length, style => style.MergeChanges(basis, next)));
        LogStyleApplied(start, length, change);
        return change;
    }

    /// <summary>選択中の文字列を取得する（クリップボードへ渡す）。</summary>
    /// <returns>選択中の文字列（選択が無い場合は空）。</returns>
    public string GetSelectedText() => _state.GetSelectedText(_text);

    /// <summary>選択中の文字列をクリップボードへコピーする。</summary>
    /// <param name="writeText">選択中の文字列をクリップボードへ書く処理。</param>
    /// <returns>書けた場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="writeText"/> が null の場合。</exception>
    /// <remarks>選択中の文字列と成功判定だけを扱い、本文や選択は変更しない。</remarks>
    public async Task<bool> TryCopyAsync(Func<string, Task<bool>> writeText)
    {
        ArgumentNullException.ThrowIfNull(writeText);

        var text = GetSelectedText();
        if (text.Length == 0)
        {
            return false;
        }

        var wrote = await writeText(text).ConfigureAwait(true);
        if (!wrote)
        {
            _log.LogClipboardWriteFailed("コピー", TextLogMessage.ClipboardWriteRejectedReason, prefix: _logPrefix);
        }

        return wrote;
    }

    /// <summary>選択中の文字列をクリップボードへ書き、成功時だけ選択範囲を削除する。</summary>
    /// <param name="writeText">選択中の文字列をクリップボードへ書く処理。</param>
    /// <returns>書けて開始時と同じ本文・選択範囲を削除できた場合は <see langword="true"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="writeText"/> が null の場合。</exception>
    /// <remarks>
    /// 非同期の待機中に本文・選択が変わると、開始時の範囲を誤って削除しない。
    /// 開始時の本文・選択範囲をスナップショットとして保持し、完了時にすべて一致する場合だけ削除する。
    /// </remarks>
    public async Task<bool> TryCutAsync(Func<string, Task<bool>> writeText)
    {
        ArgumentNullException.ThrowIfNull(writeText);

        var textSnapshot = _text.PlainText;
        var selectionStart = SelectionStart;
        var selectionLength = SelectionLength;
        var selectedText = GetSelectedText();
        var revision = Interlocked.Read(ref _revision);
        var stateSnapshot = _state;
        var stateRevision = stateSnapshot.Revision;
        if (selectedText.Length == 0)
        {
            return false;
        }

        var wrote = await writeText(selectedText).ConfigureAwait(true);
        if (!wrote)
        {
            _log.LogClipboardWriteFailed("切り取り", TextLogMessage.ClipboardWriteRejectedReason, prefix: _logPrefix);
            return false;
        }

        if (!string.Equals(_text.PlainText, textSnapshot, StringComparison.Ordinal)
            || SelectionStart != selectionStart
            || SelectionLength != selectionLength
            || !string.Equals(GetSelectedText(), selectedText, StringComparison.Ordinal)
            || Interlocked.Read(ref _revision) != revision
            || !ReferenceEquals(_state, stateSnapshot)
            || _state.Revision != stateRevision)
        {
            return false;
        }

        var change = ReplaceRange(selectionStart, selectionStart + selectionLength, string.Empty);
        return (change & TextEditChange.Text) != 0;
    }

    /// <summary>選択範囲の文字がすべて条件を満たすかどうかを返す（書式ボタンの押下状態に使う）。</summary>
    /// <param name="match">書式が条件を満たすかどうかを返す関数。</param>
    /// <returns>すべて満たす場合は <see langword="true"/>。 選択が無い場合は表示中の書式で判定する。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="match"/> が null の場合。</exception>
    public bool MatchesSelectedText(Func<TextStyle, bool> match)
    {
        ArgumentNullException.ThrowIfNull(match);
        return _state.MatchesAll(_text, match);
    }

    /// <summary>キーの割り当てが返した操作のうち、本文の操作だけを実行する。</summary>
    /// <param name="request">解決済みの操作。</param>
    /// <param name="resolveLines">本文の行を解決する関数（キャレットの上下移動だけが使う）。</param>
    /// <returns>変わった内容。 実行しない操作は <see cref="TextEditChange.None"/>。</returns>
    /// <remarks>
    /// <b>クリップボードと編集の終了は実行しない</b>: どちらも UI の仕組みを要するため <see cref="TextEditChange.None"/> を返し、
    /// UI が実行する（本クラスは UI のクリップボードもフォーカスも知らない）。
    /// </remarks>
    public TextEditChange Execute(TextEditRequest request, Func<TextLineIndex?>? resolveLines = null)
    {
        var selectionMode = request.SelectionMode;
        switch (request.Command)
        {
            case TextEditCommand.ToggleBold:
                return TransformStyle(static style => style with { IsBold = !style.IsBold });
            case TextEditCommand.ToggleItalic:
                return TransformStyle(static style => style with { IsItalic = !style.IsItalic });
            case TextEditCommand.ToggleUnderline:
                return TransformStyle(static style => style with { IsUnderline = !style.IsUnderline });
            case TextEditCommand.ToggleStrike:
                return TransformStyle(static style => style with { IsStrike = !style.IsStrike });
            case TextEditCommand.InsertLineBreak:
                return ReplaceSelection("\n");
            case TextEditCommand.DeleteBackward:
                return DeleteAtCaret(TextDeleteDirection.Backward);
            case TextEditCommand.DeleteForward:
                return DeleteAtCaret(TextDeleteDirection.Forward);
            case TextEditCommand.CaretLeft:
                return MoveCaretByCluster(-1, selectionMode);
            case TextEditCommand.CaretRight:
                return MoveCaretByCluster(1, selectionMode);
            case TextEditCommand.CaretUp:
                return MoveCaretByLine(resolveLines?.Invoke(), -1, selectionMode);
            case TextEditCommand.CaretDown:
                return MoveCaretByLine(resolveLines?.Invoke(), 1, selectionMode);
            case TextEditCommand.CaretLineStart:
                return MoveCaretToLineEdge(resolveLines?.Invoke(), TextLineEdge.Start, selectionMode);
            case TextEditCommand.CaretLineEnd:
                return MoveCaretToLineEdge(resolveLines?.Invoke(), TextLineEdge.End, selectionMode);
            case TextEditCommand.SelectAll:
                return SelectAll();
            default:
                return TextEditChange.None;
        }
    }

    /// <summary>本文を折り返して行へ配置する（表示と編集で同じ結果を使う）。</summary>
    /// <param name="bodySize">本文の領域（元画像ピクセル）。</param>
    /// <param name="measureText">文字列と書式から実寸を測る関数。</param>
    /// <param name="lineHeightFactor">行間の倍率。</param>
    /// <returns>行の並び（領域が 0 以下の場合は空）。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="measureText"/> が null の場合。</exception>
    public IReadOnlyList<TextLinePlan> ResolveLines(
        EsSize bodySize,
        Func<string, TextStyle, EsSize> measureText,
        double lineHeightFactor)
    {
        ArgumentNullException.ThrowIfNull(measureText);

        if (bodySize.Width <= 0 || bodySize.Height <= 0)
        {
            return [];
        }

        var displayText = DisplayText;
        if (ReferenceEquals(_layoutText, displayText)
            && _layoutBodySize == bodySize
            && _layoutLineHeightFactor == lineHeightFactor
            && IsSameMeasureText(_layoutMeasureText, measureText))
        {
            return _layoutLines!;
        }

        var lines = TextLayout.ResolveLines(
            displayText,
            new EsRect(0, 0, bodySize.Width, bodySize.Height),
            measureText,
            lineHeightFactor);
        _layoutText = displayText;
        _layoutBodySize = bodySize;
        _layoutLineHeightFactor = lineHeightFactor;
        _layoutMeasureText = measureText;
        _layoutLines = lines;
        return _layoutLines;
    }

    /// <summary>文字の実寸測定関数が同じ対象・メンバーを指すか判定する。</summary>
    /// <param name="left">前回の関数。</param>
    /// <param name="right">今回の関数。</param>
    /// <returns>同じ対象とメンバーなら true。</returns>
    private static bool IsSameMeasureText(
        Func<string, TextStyle, EsSize>? left,
        Func<string, TextStyle, EsSize> right)
    {
        if (left is null)
        {
            return false;
        }

        return ReferenceEquals(left.Target, right.Target) && left.Method == right.Method;
    }

    /// <summary>行と文字位置の対応を作る（表示と同じ本文で作る）。</summary>
    /// <param name="bodySize">本文の領域（元画像ピクセル）。</param>
    /// <param name="measureText">文字列と書式から実寸を測る関数。</param>
    /// <param name="lineHeightFactor">行間の倍率。</param>
    /// <returns>対応。 行が無い場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="measureText"/> が null の場合。</exception>
    public TextLineIndex? ResolveLineIndex(
        EsSize bodySize,
        Func<string, TextStyle, EsSize> measureText,
        double lineHeightFactor)
    {
        ArgumentNullException.ThrowIfNull(measureText);

        var lines = ResolveLines(bodySize, measureText, lineHeightFactor);
        var displayed = DisplayText;
        var plainText = displayed.PlainText;
        if (ReferenceEquals(_layoutLineIndexLines, lines)
            && string.Equals(_layoutLineIndexText, plainText, StringComparison.Ordinal))
        {
            return _layoutLineIndex;
        }

        var index = TextLineIndex.Create(lines, plainText);
        _layoutLineIndexLines = lines;
        _layoutLineIndexText = plainText;
        _layoutLineIndex = index;
        return index;
    }

    /// <summary>キャレットの矩形（元画像ピクセル）を求める。</summary>
    /// <param name="bodySize">本文の領域（元画像ピクセル）。</param>
    /// <param name="measureText">文字列と書式から実寸を測る関数。</param>
    /// <param name="lineHeightFactor">行間の倍率。</param>
    /// <returns>キャレットの矩形。 解決できない場合は <see langword="null"/>。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="measureText"/> が null の場合。</exception>
    /// <remarks><b>変換中の文字列の分だけ進めた位置を使う</b>: 変換候補は変換中の文字の末尾へ出す。</remarks>
    public TextCaretRect? ResolveCaretRect(
        EsSize bodySize,
        Func<string, TextStyle, EsSize> measureText,
        double lineHeightFactor)
        => ResolveLineIndex(bodySize, measureText, lineHeightFactor) is { } index
            ? index.ResolveCaret(DisplayCaretIndex, measureText)
            : null;

    /// <summary>本文の変更を記録する（文字が変わった場合だけ）。</summary>
    /// <param name="updated">変更後の本文。</param>
    /// <returns>変わった内容。</returns>
    private TextEditChange CommitText(RichText updated)
    {
        var change = Commit(updated);
        if ((change & TextEditChange.Text) != 0)
        {
            _log.LogTextChanged(Text.PlainText.Length, Text.PlainText, prefix: _logPrefix);
        }

        return change;
    }

    /// <summary>書式の適用を記録する（書式が変わった場合だけ）。</summary>
    /// <param name="start">適用する範囲の開始位置（文字数）。</param>
    /// <param name="length">適用する範囲の長さ（文字数）。</param>
    /// <param name="change">変わった内容。</param>
    private void LogStyleApplied(int start, int length, TextEditChange change)
    {
        if ((change & TextEditChange.Text) != 0)
        {
            _log.LogTextStyleApplied(Text.PlainText, start, length, prefix: _logPrefix);
        }
    }

    /// <summary>キャレットと選択範囲を記録する。</summary>
    private void LogSelection()
    {
        AdvanceRevision();
        _log.LogTextSelectionChanged(_state.CaretIndex, _state.SelectionStart, _state.SelectionLength, prefix: _logPrefix);
    }

    /// <summary>変更後の本文を書き戻す。</summary>
    /// <param name="updated">変更後の本文。</param>
    /// <returns>変わった内容。</returns>
    private TextEditChange Commit(RichText updated)
    {
        AdvanceRevision();
        if (ReferenceEquals(updated, _text))
        {
            return TextEditChange.Selection;
        }

        Text = updated;
        return TextEditChange.Text | TextEditChange.Selection;
    }

    /// <summary>本文・選択・編集状態の変更世代を進める。</summary>
    private void AdvanceRevision()
        => Interlocked.Increment(ref _revision);
}