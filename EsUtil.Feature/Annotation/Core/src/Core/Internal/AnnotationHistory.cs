using System.Text;

namespace EsUtil.Feature.Annotation.Core.Internal;

/// <summary>注釈の変更履歴（元に戻す・やり直す）。</summary>
/// <remarks>
/// <b>文書をそのまま積む</b>: <see cref="AnnotationDocument"/> は不変であるため、複製せずに参照を保持できる
/// （記録した文書が後から書き換わらない）。<br/>
/// <b>変更の前に記録する</b>: 変更後の文書を記録すると 1 手戻りがずれる。 呼び出し側は変更の直前に
/// <see cref="BeginChange"/> を呼び、変更し終えたら <see cref="CommitChange"/> を呼ぶ（ドラッグのように
/// 何度も書き換える操作は 1 手にまとまる）。<br/>
/// <b>新しい変更でやり直しは消える</b>（一般的な編集の履歴と同じ）。
/// <b>保持量は推定バイト数で制限する</b>: 保存形式の UTF-8 バイト数と文書・注釈の管理オーバーヘッドを
/// 推定して古い履歴から捨てる（件数だけで上限を決めない）。
/// </remarks>
internal sealed class AnnotationHistory(long maxRetainedBytes = AnnotationHistory.DefaultMaxRetainedBytes)
{
    /// <summary>履歴の既定の保持上限（バイト）。</summary>
    public const long DefaultMaxRetainedBytes = 64L * 1024 * 1024;

    /// <summary>元に戻すための履歴（末尾が直近）。</summary>
    private readonly List<Entry> _undo = [];

    /// <summary>やり直すための履歴（末尾が直近）。</summary>
    private readonly List<Entry> _redo = [];

    /// <summary>操作の開始時に控えた文書（操作が終わるまで積まない）。</summary>
    private AnnotationDocument? _pending;

    /// <summary>履歴の保持上限（バイト）を取得する。</summary>
    public long MaxRetainedBytes { get; } = Math.Max(1, maxRetainedBytes);

    /// <summary>元に戻す履歴とやり直す履歴の推定保持量（バイト）を取得する。</summary>
    public long RetainedMemoryBytes => _undoMemoryBytes + _redoMemoryBytes;

    private long _undoMemoryBytes;
    private long _redoMemoryBytes;

    /// <summary>元に戻せるかどうかを取得する。</summary>
    public bool CanUndo => _undo.Count > 0;

    /// <summary>やり直せるかどうかを取得する。</summary>
    public bool CanRedo => _redo.Count > 0;

    /// <summary>元に戻せる回数を取得する。</summary>
    public int UndoCount => _undo.Count;

    /// <summary>やり直せる回数を取得する。</summary>
    public int RedoCount => _redo.Count;

    /// <summary>操作の開始を記録する（変更の直前の文書を控える）。</summary>
    /// <param name="document">操作の直前の文書。</param>
    /// <remarks>
    /// <b>1 操作 = 1 手を型で表す</b>: ドラッグのように文書を何度も書き換える操作は、開始時に控えて
    /// 終了時に 1 度だけ積む（UI が「押下から離すまでで 1 手」を毎回書かない）。<br/>
    /// 控え中に再度呼ばれた場合は何もしない（最初の状態が 1 手の基準になる）。
    /// </remarks>
    public void BeginChange(AnnotationDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        _pending ??= document;
    }

    /// <summary>操作の終了を記録する（控えた文書が実際に変更されていれば積む）。</summary>
    /// <param name="document">操作し終えた文書（控えた文書と同じ内容なら積まない）。</param>
    /// <remarks>
    /// <b>変更が無い操作は積まない</b>: 選択だけのクリックや、同じ位置への移動で手数が増えないようにする。
    /// 比較は保存形式（<see cref="AnnotationJson.Serialize"/>）で行い、値の一致で判定する。
    /// </remarks>
    public void CommitChange(AnnotationDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (_pending is not { } candidate)
        {
            return;
        }

        _pending = null;
        if (ReferenceEquals(candidate, document) || string.Equals(
            AnnotationJson.Serialize(candidate),
            AnnotationJson.Serialize(document),
            StringComparison.Ordinal))
        {
            return;
        }

        Record(candidate);
    }

    /// <summary>控えを捨てる（操作を取り消したとき）。</summary>
    public void CancelChange() => _pending = null;

    /// <summary>変更の直前の文書を記録する。</summary>
    /// <param name="document">変更の直前の文書。</param>
    public void Record(AnnotationDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var entry = new Entry(document, EstimateRetainedBytes(document));
        _undo.Add(entry);
        _undoMemoryBytes += entry.MemoryBytes;
        TrimUndo();
        _redo.Clear();
        _redoMemoryBytes = 0;
    }

    /// <summary>1 手戻した文書を返す。</summary>
    /// <param name="current">現在の文書（やり直しのために保持する）。</param>
    /// <returns>戻した文書。 戻せない場合は <see langword="null"/>。</returns>
    public AnnotationDocument? Undo(AnnotationDocument current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (_undo.Count == 0)
        {
            return null;
        }

        var previousEntry = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _undoMemoryBytes -= previousEntry.MemoryBytes;

        var redoEntry = new Entry(current, EstimateRetainedBytes(current));
        _redo.Add(redoEntry);
        _redoMemoryBytes += redoEntry.MemoryBytes;
        TrimRedo();
        return previousEntry.Document;
    }

    /// <summary>1 手やり直した文書を返す。</summary>
    /// <param name="current">現在の文書（元に戻すために保持する）。</param>
    /// <returns>やり直した文書。 やり直せない場合は <see langword="null"/>。</returns>
    public AnnotationDocument? Redo(AnnotationDocument current)
    {
        ArgumentNullException.ThrowIfNull(current);

        if (_redo.Count == 0)
        {
            return null;
        }

        var nextEntry = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _redoMemoryBytes -= nextEntry.MemoryBytes;

        var undoEntry = new Entry(current, EstimateRetainedBytes(current));
        _undo.Add(undoEntry);
        _undoMemoryBytes += undoEntry.MemoryBytes;
        TrimUndo();
        return nextEntry.Document;
    }

    /// <summary>履歴を空にする。</summary>
    public void Clear()
    {
        _pending = null;
        _undo.Clear();
        _redo.Clear();
        _undoMemoryBytes = 0;
        _redoMemoryBytes = 0;
    }

    /// <summary>履歴へ保持する文書の推定保持量（バイト）を求める。</summary>
    /// <param name="document">対象の文書。</param>
    /// <returns>保存形式のUTF-8バイト数に管理オーバーヘッドを加えた推定量。</returns>
    internal static long EstimateRetainedBytes(AnnotationDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        var jsonBytes = Encoding.UTF8.GetByteCount(AnnotationJson.Serialize(document));
        var itemBytes = (long)Math.Max(0, document.Items.Length) * 256;
        return checked(jsonBytes + itemBytes + 1024);
    }

    private void TrimUndo()
    {
        while (_undoMemoryBytes > MaxRetainedBytes && _undo.Count > 0)
        {
            var oldest = _undo[0];
            _undo.RemoveAt(0);
            _undoMemoryBytes -= oldest.MemoryBytes;
        }
    }

    private void TrimRedo()
    {
        while (_redoMemoryBytes > MaxRetainedBytes && _redo.Count > 0)
        {
            var oldest = _redo[0];
            _redo.RemoveAt(0);
            _redoMemoryBytes -= oldest.MemoryBytes;
        }
    }

    private readonly record struct Entry(AnnotationDocument Document, long MemoryBytes);
}