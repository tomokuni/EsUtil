using EsUtil.Platform.Core.Imaging;

namespace EsUtil.Platform.Core.Native.Win;

/// <summary>クリップボードとの画像の受け渡しを単一所有する（Windows の <c>CF_DIB</c> を使う）。</summary>
/// <remarks>
/// <b>クリップボードの開閉・移動可能メモリ・所有権の移動は <see cref="WinClipboard"/> が単一所有する</b>。
/// 本クラスは <c>CF_DIB</c> の内容の解釈と組み立て（<see cref="WinClipboardDib"/>）と、書き込み時の再試行を担う。<br/>
/// <b>書き込みを再試行する理由</b>: 他のアプリがクリップボードを開いている短い間に当たると <c>OpenClipboard</c> は失敗する
/// （実測 2026-11-12）。 直後は空くことが多いため、短い間隔で数回試す（利用者に「コピーされない」と見せない）。<br/>
/// <b>失敗を例外にしない</b>: 他アプリが使用中・画像が無い・解釈できない場合は <see langword="false"/> を返す
/// （貼り付けやコピーを続行できる）。
/// </remarks>
public static class WinClipboardImage
{
    /// <summary>クリップボードの画像形式（<c>CF_DIB</c>）。</summary>
    private const uint CF_DIB = 8;

    /// <summary>クリップボードを開くときの再試行の回数。</summary>
    private const int OpenRetryCount = 6;

    /// <summary>クリップボードを開くときの再試行の間隔（ミリ秒）。</summary>
    private const int OpenRetryDelayMs = 30;

    /// <summary>クリップボードを読み書きする（実装は <see cref="WinClipboard"/> が単一所有する）。</summary>
    private static readonly WinClipboard s_clipboard = new();

    /// <summary>クリップボードの画像（<c>CF_DIB</c>）を読み取る。</summary>
    /// <param name="image">読み取った画像（BGRA8888・アルファ乗算済み。 所有権は呼び出し側へ移る）。 読み取れなかった場合は null。</param>
    /// <returns>読み取れた場合は <see langword="true"/>。 画像が無い・解析できない・他アプリが使用中の場合は <see langword="false"/>。</returns>
    public static bool TryRead(out EsBitmap? image)
    {
        EsBitmap? result = null;
        var read = s_clipboard.TryReadDib(CF_DIB, dib => result = WinClipboardDib.Decode(dib));
        image = read ? result : null;
        return image is not null;
    }

    /// <summary>画像をクリップボードへ書き込む（<c>CF_DIB</c>）。</summary>
    /// <param name="image">書き込む画像（BGRA8888・アルファ乗算済み）。 null 不可。</param>
    /// <param name="ownerWindow">クリップボードの所有者にするウィンドウ（<c>OpenClipboard</c> の引数）。</param>
    /// <returns>書き込めた場合は <see langword="true"/>。 他アプリが使用中・確保できない場合は <see langword="false"/>。</returns>
    /// <remarks>
    /// 32bpp・圧縮なし・下から上（<c>biHeight</c> が正値）の DIB を組み立てて <see cref="WinClipboard.TryWriteDib"/> へ渡す。<br/>
    /// クリップボードを開けない状態（他アプリが使用中）に当たることはあるため、短い間隔で数回試す。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> が null の場合。</exception>
    public static bool TryWrite(EsReadOnlyBitmap image, IntPtr ownerWindow)
    {
        ArgumentNullException.ThrowIfNull(image);

        var dib = WinClipboardDib.Encode(image);
        if (dib.Length == 0)
        {
            return false;
        }

        for (var attempt = 0; attempt < OpenRetryCount; attempt++)
        {
            if (WinClipboard.TryWriteDib(dib, ownerWindow))
            {
                return true;
            }

            if (attempt + 1 < OpenRetryCount)
            {
                Thread.Sleep(OpenRetryDelayMs);
            }
        }

        return false;
    }

    /// <summary>画像ファイルを等倍で読み込んでクリップボードへ書き込む（<c>CF_DIB</c>）。</summary>
    /// <param name="filePath">読み込む画像ファイルのパス。 null 不可。</param>
    /// <param name="ownerWindow">クリップボードの所有者にするウィンドウ（<c>OpenClipboard</c> の引数）。</param>
    /// <returns>書き込めた場合は <see langword="true"/>。 復号できない・他アプリが使用中の場合は <see langword="false"/>。</returns>
    /// <remarks>
    /// 一覧に表示している縮小画像ではなく元のファイルを等倍で読み込む（縮小すると貼り付け先で粗くなる）。<br/>
    /// 復号の失敗は例外にせず <see langword="false"/> で表す（記録は呼び出し側が行う）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> が null の場合。</exception>
    public static bool TryWriteFile(string filePath, IntPtr ownerWindow)
    {
        ArgumentNullException.ThrowIfNull(filePath);

        try
        {
            using var image = EsReadOnlyBitmap.Load(filePath);
            return TryWrite(image, ownerWindow);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 復号できない・削除競合などはコピーしない（記録は呼び出し側が行う）
            return false;
        }
    }
}
