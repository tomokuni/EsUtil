namespace EsUtil.Feature.Thumbnail;

/// <summary>サムネイル生成を優先度付きでスケジュールする公開契約。</summary>
public interface IThumbnailGenerationScheduler : IDisposable
{
    /// <summary>サムネイル生成が表示中かどうかを取得または設定する。</summary>
    bool IsActive { get; set; }

    /// <summary>未実行のサムネイル生成要求の件数を取得する。</summary>
    int PendingCount { get; }

    /// <summary>サムネイル生成要求を積む。</summary>
    /// <param name="work">生成処理。</param>
    /// <returns>積んだ要求。</returns>
    ThumbnailRequest Enqueue(Func<CancellationToken, ValueTask> work);

    /// <summary>優先度を指定してサムネイル生成要求を積む。</summary>
    /// <param name="priority">優先度。</param>
    /// <param name="work">生成処理。</param>
    /// <returns>積んだ要求。</returns>
    ThumbnailRequest Enqueue(ThumbnailPriority priority, Func<CancellationToken, ValueTask> work);

    /// <summary>未実行の要求の優先度を変更する。</summary>
    /// <param name="request">対象の要求。</param>
    /// <param name="priority">新しい優先度。</param>
    /// <returns>変更できた場合はtrue。</returns>
    bool TryReprioritize(ThumbnailRequest request, ThumbnailPriority priority);

    /// <summary>未実行の要求を捨て、実行中の要求へ中断を伝える。</summary>
    void Clear();

    /// <summary>スケジューラの未実行要求を表す契約型。</summary>
    public sealed class ThumbnailRequest
    {
        internal ThumbnailRequest(
            long generation,
            Func<CancellationToken, ValueTask> body,
            ThumbnailPriority priority,
            CancellationToken stale)
        {
            Generation = generation;
            Body = body;
            Priority = priority;
            Stale = stale;
        }

        internal long Generation { get; }
        internal Func<CancellationToken, ValueTask> Body { get; }
        internal ThumbnailPriority Priority { get; set; }
        internal CancellationToken Stale { get; }
        internal bool IsQueued { get; set; }
    }
}
