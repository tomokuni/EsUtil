using EsUtil.Platform.Core.Capture;
using EsUtil.Platform.Core.Common;
using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Platform.Core;

/// <summary>キャプチャ（種別）機能の窓口。</summary>
/// <remarks>
/// 機能の型は <see cref="EsUtil.Platform.Core.Capture"/>（<see cref="CaptureType"/>）に置く。<br/>
/// 本クラスは<b>利用側が <c>using EsUtil.Platform.Core;</c> だけで種別の解釈を行えるようにする</b>ための窓口であり、<br/>
/// <b>実装を持たない</b>（判断は各型が単一所有し、本クラスは委譲する）。
/// </remarks>
public static class EsCapture
{
    /// <summary>文字列（設定ファイル・コマンド ラインの値）からキャプチャ種別を解釈する。</summary>
    /// <param name="name">種別の名前。</param>
    /// <param name="captureType">解釈した種別。 解釈できなかった場合は <c>ScreenSelect</c>。</param>
    /// <returns>解釈できた場合は <see langword="true"/>。</returns>
    /// <remarks>数値文字列は受理しない（列挙に無い値を弾く。 判断は <see cref="EnumCanonical"/> が単一所有する）。</remarks>
    public static bool TryParseType(string name, out CaptureType captureType) => EnumCanonical.TryParse(name, out captureType);

    /// <summary>仮想スクリーンの取得をタイムアウト付きで待つ。</summary>
    /// <param name="captureTask">仮想スクリーン取得のタスク。</param>
    /// <param name="timeout">待ち時間の上限。</param>
    /// <returns>取得できた画像。タイムアウトまたは取得失敗の場合は <see langword="null"/>。</returns>
    /// <remarks>
    /// タイムアウトした場合は遅れて完了した未使用の画像を破棄する。取得に失敗して
    /// <see langword="null"/>を返した場合は破棄する対象がない。取得タスク自体の例外は呼び出し側へ伝搬する。
    /// タイムアウト値は利用側の運用方針であり、このメソッドへ渡す。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="captureTask"/>が<see langword="null"/>の場合。</exception>
    public static async Task<EsBitmap?> AwaitVirtualScreenAsync(
        Task<EsBitmap?> captureTask, TimeSpan timeout)
    {
        ArgumentNullException.ThrowIfNull(captureTask);

        using var timeoutSource = new CancellationTokenSource();
        var done = await Task.WhenAny(captureTask, Task.Delay(timeout, timeoutSource.Token)).ConfigureAwait(false);
        await timeoutSource.CancelAsync().ConfigureAwait(false);

        if (done != captureTask)
        {
            _ = captureTask.ContinueWith(
                static t =>
                {
                    if (t.IsCompletedSuccessfully)
                    {
                        t.Result?.Dispose();
                    }
                },
                TaskScheduler.Default);
            return null;
        }

        return await captureTask.ConfigureAwait(false);
    }
}
