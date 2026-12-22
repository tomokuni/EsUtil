using EsUtil.Platform.Core.Geometry;
using EsUtil.Platform.Core.Imaging;
using EsUtil.Ui.WinForms.Interop.Imaging;
using DrawingBitmap = System.Drawing.Bitmap;

namespace EsUtil.Ui.WinForms.Loupe;

/// <summary>ルーペの切り出し領域をGDI+ビットマップへキャッシュする。</summary>
/// <remarks>
/// 同じ拡大元と切り出し矩形が続く間はビットマップを再利用し、矩形または拡大元が変わったときだけ置き換える。
/// 保持と破棄はこの型が単一所有する。
/// </remarks>
internal sealed class LoupeRegionCache : IDisposable
{
    private readonly Lock _gate = new();
    private EsReadOnlyBitmap? _source;
    private EsRectInt _crop;
    private DrawingBitmap? _bitmap;
    private bool _disposed;

    /// <summary>切り出しビットマップの再利用数。</summary>
    internal int HitCount { get; private set; }

    /// <summary>切り出しビットマップを新しく作った回数。</summary>
    internal int MissCount { get; private set; }

    /// <summary>切り出しビットマップを取得する。</summary>
    /// <param name="source">拡大元の画像。</param>
    /// <param name="crop">切り出し矩形（元画像ピクセル）。</param>
    /// <returns>切り出し済みのGDI+ビットマップ。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> が null の場合。</exception>
    public DrawingBitmap Get(EsReadOnlyBitmap source, EsRectInt crop)
    {
        ArgumentNullException.ThrowIfNull(source);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (source.IsDisposed)
            {
                _bitmap?.Dispose();
                _bitmap = null;
                _source = null;
                _crop = EsRectInt.Empty;
                ObjectDisposedException.ThrowIf(true, source);
            }

            if (ReferenceEquals(_source, source)
                && _crop == crop
                && _bitmap is not null)
            {
                HitCount++;
                return _bitmap;
            }

            var next = EsBitmapDrawingInterop.CopyRegion(
                source,
                crop.X,
                crop.Y,
                crop.Width,
                crop.Height);
            var previous = _bitmap;
            _source = source;
            _crop = crop;
            _bitmap = next;
            previous?.Dispose();
            MissCount++;
            return next;
        }
    }

    /// <summary>保持中の切り出しビットマップを解放する。</summary>
    public void Clear()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _bitmap?.Dispose();
            _bitmap = null;
            _source = null;
            _crop = EsRectInt.Empty;
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _bitmap?.Dispose();
            _bitmap = null;
            _source = null;
            _crop = EsRectInt.Empty;
        }
    }
}
