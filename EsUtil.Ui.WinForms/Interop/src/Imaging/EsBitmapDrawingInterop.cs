using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using EsUtil.Platform.Core.Imaging;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingImageLockMode = System.Drawing.Imaging.ImageLockMode;
using DrawingPixelFormat = System.Drawing.Imaging.PixelFormat;
using DrawingRectangle = System.Drawing.Rectangle;

namespace EsUtil.Ui.WinForms.Interop.Imaging;

/// <summary>コアの画像（<see cref="EsReadOnlyBitmap"/>）から GDI+ の <see cref="DrawingBitmap"/> を作る。</summary>
/// <remarks>
/// <b>なぜ本プロジェクトが持つか</b>: <c>System.Drawing</c> は Windows 専用の外部パッケージであるため、<br/>
/// 「外部パッケージへ依存しない」を判定基準とする <c>EsUtil.Platform.Core</c> へは置けない。<br/>
/// GDI+ で描く層（本プロジェクトの表示ビューと、それを参照する UI 実装）が共用する入口を本クラスが単一所有する。<br/>
/// <br/>
/// <b>ピクセル形式</b>: コアの画像は BGRA8888・アルファ乗算済みであるため、GDI+ の <c>Format32bppPArgb</c>（同じ並び・同じ乗算）を使う<br/>
/// （形式が一致しないと成分の順序が入れ替わる）。<br/>
/// <br/>
/// <b>所有権</b>: <see cref="ToDrawingBitmap"/> が返すビットマップは複製であり、呼び出し側が所有する（破棄も呼び出し側）。<br/>
/// 同一ソースを複数のコントロールへ渡す運用では <see cref="AcquireDrawingBitmap"/> が返す <see cref="DrawingBitmapLease"/> を使い、<br/>
/// GDI+ ビットマップを共有してリースが0になった時点で解放する。<br/>
/// 引数の <see cref="EsReadOnlyBitmap"/> の所有権は移動しない（読み取るだけであり、破棄もしない）。<br/>
/// <b>複製は高価</b>: 1 回の呼び出しが全面の画素を複製するため、描画のたびに呼ばず、<br/>
/// 画像が差し替わった時点で 1 度だけ作って保持する（保持と破棄は呼び出し側）。<br/>
/// UI スレッドに依存しないため <c>[Fact]</c> で並列検証できる。
/// </remarks>
public static class EsBitmapDrawingInterop
{
    /// <summary>同一コア画像へ共有するGDI+ビットマップのエントリ。</summary>
    private static readonly ConditionalWeakTable<EsReadOnlyBitmap, DrawingBitmapEntry> s_entries = new();

    /// <summary>共有エントリとリース数の更新を直列化するロック。</summary>
    private static readonly Lock s_gate = new();

    /// <summary>現在の共有ビットマップリース数（テストと実メモリ測定用）。</summary>
    private static int s_activeLeaseCount;

    /// <summary>現在保持している共有GDI+ビットマップのエントリ数（テストと実メモリ測定用）。</summary>
    private static int s_activeEntryCount;

    /// <summary>現在保持しているGDI+ビットマップの推定バイト数（テストと実メモリ測定用）。</summary>
    private static long s_retainedMemoryBytes;

    /// <summary>現在の共有ビットマップリース数を取得する。</summary>
    internal static int ActiveLeaseCount
    {
        get { lock (s_gate) return s_activeLeaseCount; }
    }

    /// <summary>現在保持している共有GDI+ビットマップのエントリ数を取得する。</summary>
    internal static int ActiveEntryCount
    {
        get { lock (s_gate) return s_activeEntryCount; }
    }

    /// <summary>現在保持しているGDI+ビットマップの推定バイト数を取得する。</summary>
    internal static long RetainedMemoryBytes
    {
        get { lock (s_gate) return s_retainedMemoryBytes; }
    }

    /// <summary>コアの画像に対応するGDI+ビットマップを取得し、リースを発行する。</summary>
    /// <param name="source">複製元の画像。 null または破棄済みは不可。</param>
    /// <returns>同一ソースが既に保持しているビットマップを共有するリース。</returns>
    public static DrawingBitmapLease AcquireDrawingBitmap(EsReadOnlyBitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ObjectDisposedException.ThrowIf(source.IsDisposed, source);

        lock (s_gate)
        {
            if (!s_entries.TryGetValue(source, out var entry))
            {
                var (bitmap, memoryBytes) = CreateDrawingBitmap(source);
                entry = new DrawingBitmapEntry(bitmap, memoryBytes);
                s_entries.Add(source, entry);
                s_activeEntryCount++;
                s_retainedMemoryBytes += memoryBytes;
            }

            entry.LeaseCount++;
            s_activeLeaseCount++;
            return new DrawingBitmapLease(source, entry);
        }
    }

    /// <summary>GDI+ビットマップのリースを解放する。</summary>
    internal static void ReleaseDrawingBitmap(EsReadOnlyBitmap source, DrawingBitmapEntry entry)
    {
        lock (s_gate)
        {
            if (entry.LeaseCount <= 0)
            {
                return;
            }

            entry.LeaseCount--;
            s_activeLeaseCount--;

            if (entry.LeaseCount == 0)
            {
                s_entries.Remove(source);
                s_activeEntryCount--;
                s_retainedMemoryBytes -= entry.MemoryBytes;
                entry.DisposeBitmap();
            }
        }
    }

    /// <summary>コア画像からGDI+ビットマップと保持バイト数を生成する。</summary>
    private static (DrawingBitmap Bitmap, long MemoryBytes) CreateDrawingBitmap(EsReadOnlyBitmap source)
    {
        ObjectDisposedException.ThrowIf(source.IsDisposed, source);

        var destination = new DrawingBitmap(
            source.Width,
            source.Height,
            DrawingPixelFormat.Format32bppPArgb);
        BitmapData data;
        try
        {
            data = destination.LockBits(
                new DrawingRectangle(0, 0, source.Width, source.Height),
                DrawingImageLockMode.WriteOnly,
                DrawingPixelFormat.Format32bppPArgb);
        }
        catch
        {
            // LockBitsの失敗は確保済みのGDI+ビットマップだけを破棄し、例外は呼び出し側へ伝搬する（記録は公開ファサードが行う）
            destination.Dispose();
            throw;
        }
        try
        {
            CopyRows(source, data);
        }
        catch
        {
            // GDI+ビットマップ生成の途中失敗は確保済みの資源だけを破棄し、例外は呼び出し側へ伝搬する（記録は公開ファサードが行う）
            try
            {
                destination.UnlockBits(data);
            }
            catch (ExternalException)
            {
                // ロック解除の例外を記録せず、複製の元の例外へ集中させる
            }
            catch (InvalidOperationException)
            {
                // ロック解除の例外を記録せず、複製の元の例外へ集中させる
            }
            catch (ArgumentException)
            {
                // ロック解除の例外を記録せず、複製の元の例外へ集中させる
            }
            destination.Dispose();
            throw;
        }

        try
        {
            destination.UnlockBits(data);
        }
        catch (SystemException)
        {
            // ロック解除に失敗した場合も確保済みのビットマップだけを破棄し、例外は呼び出し側へ伝搬する（記録は公開ファサードが行う）
            destination.Dispose();
            throw;
        }
        return (destination, (long)data.Stride * source.Height);
    }

    /// <summary>コアの画像を GDI+ のビットマップへ複製する。</summary>
    /// <param name="source">コピー元の画像（読み取りのみ。 破棄しない）。 null 不可。</param>
    /// <returns>複製したビットマップ（<c>Format32bppPArgb</c>）。 所有権は呼び出し側へ移る。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="source"/> が破棄済みの場合。</exception>
    /// <remarks>
    /// 行幅（<c>Stride</c>）は画像ごとに異なりうるため、行単位でコピーする。
    /// </remarks>
    public static DrawingBitmap ToDrawingBitmap(EsReadOnlyBitmap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var (bitmap, _) = CreateDrawingBitmap(source);
        return bitmap;
    }

    /// <summary>画像の一部を GDI+ のビットマップへ複製する。</summary>
    /// <param name="source">コピー元の画像（読み取りのみ。 破棄しない）。 null 不可。</param>
    /// <param name="x">複製する領域の左上 X（画像のピクセル座標）。 領域は画像の内側であること（呼び出し側が切り詰める）。</param>
    /// <param name="y">複製する領域の左上 Y（画像のピクセル座標）。</param>
    /// <param name="width">複製する領域の幅（ピクセル）。 1 以上。</param>
    /// <param name="height">複製する領域の高さ（ピクセル）。 1 以上。</param>
    /// <returns>複製したビットマップ（<c>Format32bppPArgb</c>）。 所有権は呼び出し側へ移る。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    /// <exception cref="ArgumentOutOfRangeException">領域が不正（幅・高さが 1 未満、または画像の外へ出る）な場合。</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="source"/> が破棄済みの場合。</exception>
    /// <remarks>
    /// 描画のたびの複製を小さく保つための入口である（拡大画像の切り出し領域だけを複製する）。<br/>
    /// 行幅（<c>Stride</c>）は画像ごとに異なりうるため、行単位でコピーする。
    /// </remarks>
    public static DrawingBitmap CopyRegion(EsReadOnlyBitmap source, int x, int y, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(source);
        ObjectDisposedException.ThrowIf(source.IsDisposed, source);
        if (width < 1 || height < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(width), width, "複製する領域は 1 ピクセル以上である必要があります。");
        }

        if (x < 0 || y < 0 || x + width > source.Width || y + height > source.Height)
        {
            throw new ArgumentOutOfRangeException(nameof(x), x, "複製する領域が画像の外へ出ています。");
        }

        var destination = new DrawingBitmap(width, height, DrawingPixelFormat.Format32bppPArgb);
        BitmapData data;
        try
        {
            data = destination.LockBits(
                new DrawingRectangle(0, 0, width, height),
                DrawingImageLockMode.WriteOnly,
                DrawingPixelFormat.Format32bppPArgb);
        }
        catch
        {
            // LockBitsの失敗は確保済みのGDI+ビットマップだけを破棄し、例外は呼び出し側へ伝搬する（記録は公開ファサードが行う）
            destination.Dispose();
            throw;
        }
        try
        {
            CopyRows(source, x, y, width, height, data);
        }
        catch
        {
            // 画素の複製に失敗した場合はロックとビットマップを解放し、例外は呼び出し側へ伝搬する（記録は公開ファサードが行う）
            try
            {
                destination.UnlockBits(data);
            }
            catch (ExternalException)
            {
                // ロック解除の例外を記録せず、複製の元の例外へ集中させる
            }
            catch (InvalidOperationException)
            {
                // ロック解除の例外を記録せず、複製の元の例外へ集中させる
            }
            catch (ArgumentException)
            {
                // ロック解除の例外を記録せず、複製の元の例外へ集中させる
            }
            destination.Dispose();
            throw;
        }

        try
        {
            destination.UnlockBits(data);
        }
        catch (SystemException)
        {
            // ロック解除に失敗した場合も確保済みのビットマップだけを破棄し、例外は呼び出し側へ伝搬する（記録は公開ファサードが行う）
            destination.Dispose();
            throw;
        }

        return destination;
    }

    /// <summary>画像の指定領域の行を、ロック済みのビットマップへコピーする。</summary>
    /// <param name="source">コピー元の画像。</param>
    /// <param name="x">領域の左上 X（画像のピクセル座標）。</param>
    /// <param name="y">領域の左上 Y（画像のピクセル座標）。</param>
    /// <param name="width">領域の幅（ピクセル）。</param>
    /// <param name="height">領域の高さ（ピクセル）。</param>
    /// <param name="data">ロック済みのコピー先（コピー先の行幅は <c>Stride</c>）。</param>
    /// <remarks><see cref="CopyRows(EsReadOnlyBitmap, BitmapData)"/> と同じ手順を、領域の範囲だけで行う。</remarks>
    private static void CopyRows(EsReadOnlyBitmap source, int x, int y, int width, int height, BitmapData data)
    {
        var bytesPerPixel = EsReadOnlyBitmap.BytesPerPixel;
        var rowBytes = width * bytesPerPixel;
        var pixels = source.ReadOnlyPixels;
        var row = new byte[rowBytes];

        for (var offset = 0; offset < height; offset++)
        {
            pixels.Slice(((y + offset) * source.Stride) + (x * bytesPerPixel), rowBytes).CopyTo(row);
            Marshal.Copy(row, 0, nint.Add(data.Scan0, offset * data.Stride), rowBytes);
        }
    }
    /// <summary>画像の全行を、ロック済みのビットマップへコピーする。</summary>
    /// <param name="source">コピー元の画像。</param>
    /// <param name="data">ロック済みのコピー先（コピー先の行幅は <c>Stride</c>）。</param>
    /// <remarks>
    /// <b>1 行ずつ配列を経由する理由</b>: コピー元はアンマネージド メモリの span、コピー先は GDI+ が確保した<br/>
    /// ポインタであり、両者を直接つなぐ API が無い（<c>unsafe</c> を使わない方針のため、行ごとに<br/>
    /// <see cref="Marshal.Copy(byte[], int, nint, int)"/> で書き込む）。
    /// </remarks>
    private static void CopyRows(EsReadOnlyBitmap source, BitmapData data)
    {
        var bytesPerPixel = EsReadOnlyBitmap.BytesPerPixel;
        var rowBytes = source.Width * bytesPerPixel;
        var pixels = source.ReadOnlyPixels;
        var row = new byte[rowBytes];

        for (var offset = 0; offset < source.Height; offset++)
        {
            pixels.Slice((offset * source.Stride), rowBytes).CopyTo(row);
            Marshal.Copy(row, 0, nint.Add(data.Scan0, offset * data.Stride), rowBytes);
        }
    }

    /// <summary>GDI+ のビットマップから読み取り専用の画像を生成する。</summary>
    /// <param name="bitmap">変換元のビットマップ（読み取りのみ。 破棄しない）。 null 不可。</param>
    /// <returns>生成した画像（読み取り専用）。 所有権は呼び出し側へ移る。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bitmap"/> が null の場合。</exception>
    /// <remarks>
    /// <b>書き換えが要る場合</b>は <see cref="ToEsBitmap"/> を使う（読み取り専用の画像は書き換えられない）。<br/>
    /// 画素は <c>Format32bppPArgb</c> として読み取る（コアの画像と同じ並び・同じアルファ乗算）。
    /// </remarks>
    public static EsReadOnlyBitmap ToEsReadOnlyBitmap(DrawingBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        var height = bitmap.Height;
        return EsReadOnlyBitmap.CreateFilled(
            bitmap.Width, height, destination => CopyRowsToSpan(bitmap, destination, height));
    }

    /// <summary>GDI+ のビットマップから書き換え可能な画像を生成する。</summary>
    /// <param name="bitmap">変換元のビットマップ（読み取りのみ。 破棄しない）。 null 不可。</param>
    /// <returns>生成した画像（書き換え可能）。 所有権は呼び出し側へ移る。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bitmap"/> が null の場合。</exception>
    /// <remarks><b>貼り付けのように書き換える可能性がある</b>画像に使う。</remarks>
    public static EsBitmap ToEsBitmap(DrawingBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);

        var height = bitmap.Height;
        return EsBitmap.CreateFilled(
            bitmap.Width, height, destination => CopyRowsToSpan(bitmap, destination, height));
    }

    /// <summary>ビットマップの全行を、コアの画像のバッファへコピーする。</summary>
    /// <param name="bitmap">変換元のビットマップ（未ロック）。</param>
    /// <param name="destination">コピー先（<c>行幅 × 高さ</c> バイト以上）。</param>
    /// <param name="height">コピーする行数。</param>
    /// <remarks>
    /// <b>上書きされない右端を透明にする</b>: 元の行幅がコピー先より小さい場合は、行ごとに不足する分を 0 にする<br/>
    /// （GDI+ の行幅は 4 バイト境界へ切り上げられるため、行単位のコピーでは覆われない領域が残りうる）。
    /// </remarks>
    private static void CopyRowsToSpan(DrawingBitmap bitmap, Span<byte> destination, int height)
    {
        if (height <= 0)
        {
            return;
        }

        var destinationStride = destination.Length / height;
        var data = bitmap.LockBits(
            new DrawingRectangle(0, 0, bitmap.Width, bitmap.Height),
            DrawingImageLockMode.ReadOnly,
            DrawingPixelFormat.Format32bppPArgb);
        try
        {
            var rowBytes = Math.Min(destinationStride, data.Stride);
            if (rowBytes <= 0)
            {
                return;
            }

            if (data.Stride < destinationStride)
            {
                destination.Clear();
            }

            var row = new byte[rowBytes];
            for (var y = 0; y < height; y++)
            {
                Marshal.Copy(nint.Add(data.Scan0, y * data.Stride), row, 0, rowBytes);
                row.CopyTo(destination.Slice(y * destinationStride, rowBytes));
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}
