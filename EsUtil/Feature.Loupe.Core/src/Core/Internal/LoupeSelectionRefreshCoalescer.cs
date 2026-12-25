namespace EsUtil.Feature.Loupe.Core.Internal;

/// <summary>ルーペの選択破線更新要求をUIフレーム単位へ集約する内部状態。</summary>
/// <remarks>
/// ドラッグ中は選択矩形の変更通知が連続するため、要求ごとにルーペを再描画すると再生成とフレーム待ちが重なる。<br/>
/// 本型は「保留中か」「要求した回数」「実行した回数」だけを保持し、実行のスケジューラーは各UIが所有する。
/// </remarks>
internal sealed class LoupeSelectionRefreshCoalescer
{
    /// <summary>現在、フレーム実行待ちの要求があるかどうか。</summary>
    private bool _pending;

    /// <summary>SelectionChangedから受けた更新要求の回数（テスト用）。</summary>
    internal int RequestCount { get; private set; }

    /// <summary>フレームへ集約されて実際に実行された更新回数（テスト用）。</summary>
    internal int ExecutionCount { get; private set; }

    /// <summary>更新要求を登録する。</summary>
    /// <returns>実行を新しくスケジュールする場合は true、既に保留中なら false。</returns>
    internal bool Request()
    {
        RequestCount++;
        if (_pending)
        {
            return false;
        }

        _pending = true;
        return true;
    }

    /// <summary>保留中の更新を実行完了する。</summary>
    internal void Complete()
    {
        if (!_pending)
        {
            return;
        }

        _pending = false;
        ExecutionCount++;
    }

    /// <summary>保留中の更新をキャンセルする。</summary>
    internal void Cancel()
    {
        _pending = false;
    }
}
