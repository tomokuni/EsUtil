using EsUtil.Feature.Thumbnail.Logging;
using EsUtil.Platform.Core.Caching;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Platform.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace EsUtil.Feature.Thumbnail.Core.Internal;

/// <summary>画像ファイルを縮小して一覧用のサムネイルとして読み込むローダー。</summary>
/// <remarks>
/// <b>縮小はデコード時に行う</b>: コアの <see cref="EsReadOnlyBitmap.Load(string, int)"/> へ長辺の上限を渡し、
/// WIC のスケーラーで<b>デコードしながら縮小する</b>（原寸のバッファを確保しない）。 4K の画像を多数並べても
/// 使用量が増えない。<br/>
/// <b>画質は 1 つに揃える</b>: 補間は Fant（画素の面積平均に近い）であり、UI 版ごとに補間が違うことがない。<br/>
/// <b>EXIF の向きを適用する</b>: 回転した JPEG も正しい向きで読める（コアの <see cref="EsReadOnlyBitmap.Load(string, int)"/>
/// が回転してから縮小する）。<br/>
/// <b>キャッシュ</b>: 同一ファイル・同一サイズの結果を共有する。 ファイルの更新日時をキーに含めるため、
/// 内容が変われば再デコードされる。 容量管理は <see cref="CapacityLimitedCache{TKey, TValue}"/> が単一所有し、
/// 上限を超えると <see cref="EsReadOnlyBitmap"/> が破棄されてから消える
/// （そのため上限は呼び出し側が表示する件数を渡す）。<br/>
/// <b>失敗時</b>: 存在しない・非画像・破損などの場合は null を返す（例外にしない。 一覧を壊さない）。<br/>
/// 読み込みに失敗した場合は、ロガーを渡したときに Warning で記録する（渡さない場合は記録しない）。<br/>
/// <b>スレッド</b>: 背景の生成からも呼べる（キャッシュの上限判定・登録は直列化される。 デコードは並列のまま）。<br/>
/// <b>本層に置く理由</b>: 画素の型（<see cref="EsReadOnlyBitmap"/>）だけで完結して UI に依存せず、
/// 「画像でなければ null」「上限は表示件数」という<b>一覧の意味論</b>を持つ（汎用の画像 API へ混ぜると意味が広がりすぎる）。
/// </remarks>
internal static class ThumbnailImageLoader
{
    /// <summary>デコード結果のキャッシュ（キー: パス・要求サイズ・更新日時）。</summary>
    private static readonly CapacityLimitedCache<(string Path, int Size, DateTime LastWrite), DecodeResult> s_cache =
        new(static key => Decode(key.Path, key.Size));

    /// <summary>画像ファイルを読み込み、長辺が指定サイズを超えないサムネイルを返す。</summary>
    /// <param name="filePath">対象のファイルパス。</param>
    /// <param name="maxSize">サムネイルの長辺の上限（ピクセル）。 0 以下は 1 として扱う。</param>
    /// <param name="capacity">キャッシュの最大保持数（一覧が表示する件数を渡す）。 1 未満は 1 として扱う。</param>
    /// <param name="logger">読み込みの失敗を記録するロガー。 null の場合は記録しない。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <returns>サムネイル画像。 読み込めない場合は null。</returns>
    /// <remarks>
    /// 1. 画像の拡張子でなければ読み込まずに null を返す。<br/>
    /// 2. キャッシュにあればそれを返す（キャッシュの値は本クラスが所有し、呼び出し側は破棄しない）。<br/>
    /// 3. 無ければ縮小してキャッシュへ登録する。<br/>
    /// 4. 読み込めない場合は null を返し、<paramref name="logger"/> が指定されていれば Warning で記録する。<br/>
    /// <b>保持数を呼び出し側が渡す理由</b>: 一覧が表示する件数より小さい上限だと、生成の途中で表示中の
    /// サムネイルが破棄される（上限超過時はキャッシュが保持する値を破棄するため、描画が破棄済みの
    /// バッファーへ触れる）。
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> が null の場合。</exception>
    public static EsReadOnlyBitmap? Load(
        string filePath,
        int maxSize,
        int capacity,
        ILogger? logger = null,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        logger ??= NullLogger.Instance;

        if (!EsImageFileExtensions.IsImageFile(filePath))
        {
            return null;
        }

        var size = Math.Max(1, maxSize);
        s_cache.Capacity = Math.Max(1, capacity);

        try
        {
            var key = (Path: filePath, Size: size, LastWrite: File.GetLastWriteTimeUtc(filePath));
            var result = s_cache.GetOrAdd(key);
            if (result.Error is not null)
            {
                logger.LogLoadFailed(result.Error, filePath, prefix: logPrefix);
            }

            return result.Bitmap;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // アクセス拒否・削除競合など、ファイルの状態による失敗は「表示できない」として扱う
            logger.LogLoadFailed(ex, filePath, prefix: logPrefix);
            return null;
        }
    }

    /// <summary>キャッシュに既にあるサムネイルだけを取得する（ファイルを復号しない）。</summary>
    /// <param name="filePath">対象のファイルパス。</param>
    /// <param name="maxSize">サムネイルの長辺の上限（ピクセル）。 0 以下は 1 として扱う。</param>
    /// <param name="capacity">キャッシュの最大保持数。 1 未満は 1 として扱う。</param>
    /// <param name="bitmap">キャッシュにあるサムネイル。 無い場合は null。</param>
    /// <param name="logger">キャッシュの参照に失敗した場合に記録するロガー。 null の場合は記録しない。</param>
    /// <param name="logPrefix">ログの接頭辞。未指定または空白の場合は既定値を使う。</param>
    /// <returns>キャッシュにある場合は true。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filePath"/> が null の場合。</exception>
    public static bool TryGetCached(
        string filePath,
        int maxSize,
        int capacity,
        out EsReadOnlyBitmap? bitmap,
        ILogger? logger = null,
        string? logPrefix = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        logger ??= NullLogger.Instance;

        var size = Math.Max(1, maxSize);
        s_cache.Capacity = Math.Max(1, capacity);

        try
        {
            var key = (Path: filePath, Size: size, LastWrite: File.GetLastWriteTimeUtc(filePath));
            if (s_cache.TryGetValue(key, out var result))
            {
                bitmap = result.Bitmap;
                return bitmap is not null;
            }

            bitmap = null;
            return false;
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 更新日時の取得に失敗してもキャッシュ判定だけを失敗として扱い、一覧の表示を続ける
            logger.LogLoadFailed(ex, filePath, prefix: logPrefix);
            bitmap = null;
            return false;
        }
    }

    /// <summary>画像ファイルを縮小してデコードする。</summary>
    /// <param name="filePath">対象のファイルパス。</param>
    /// <param name="maxSize">長辺の上限（ピクセル）。 1 以上。</param>
    /// <returns>デコード結果（画像、または失敗の理由）。</returns>
    /// <remarks>
    /// <b>失敗は例外にしない</b>: 非画像・破損・削除競合は失敗の理由を結果へ入れて返す（記録は <see cref="Load"/> が行う）。
    /// </remarks>
    private static DecodeResult Decode(string filePath, int maxSize)
    {
        try
        {
            return new DecodeResult(EsReadOnlyBitmap.Load(filePath, maxSize), null);
        }
        catch (Exception ex) when (EsErrors.IsRecoverable(ex))
        {
            // 非画像・破損・削除競合は「表示できない」として扱う（一覧を壊さない）
            return new DecodeResult(null, ex);
        }
    }

    /// <summary>デコード結果（キャッシュが保持し、破棄時に画像も破棄する）。</summary>
    /// <param name="bitmap">デコードした画像。 失敗した場合は null。</param>
    /// <param name="error">失敗の理由。 成功した場合は null。</param>
    private sealed class DecodeResult(EsReadOnlyBitmap? bitmap, Exception? error) : IDisposable
    {
        /// <summary>デコードした画像（失敗した場合は null）。</summary>
        public EsReadOnlyBitmap? Bitmap { get; } = bitmap;

        /// <summary>失敗の理由（成功した場合は null）。</summary>
        public Exception? Error { get; } = error;

        /// <inheritdoc/>
        public void Dispose() => Bitmap?.Dispose();
    }
}
